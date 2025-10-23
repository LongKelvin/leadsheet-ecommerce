using System.Text;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using UserService.Application.Events;
using UserService.Application.Events.Handlers;

namespace UserService.Infrastructure.Messaging
{
    /// <summary>
    /// Background service that consumes email confirmation events from RabbitMQ
    /// and processes them with retry logic using Polly.
    /// </summary>
    public class EmailConfirmationEventConsumer : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<EmailConfirmationEventConsumer> _logger;
        private readonly RabbitMQOptions _options;
        private IConnection? _connection;
        private IChannel? _channel;

        public EmailConfirmationEventConsumer(
            IServiceProvider serviceProvider,
            IOptions<RabbitMQOptions> options,
            ILogger<EmailConfirmationEventConsumer> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _options = options.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await InitializeRabbitMQConnection();
                await ConsumeEvents(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in EmailConfirmationEventConsumer");
                throw;
            }
        }

        private async Task InitializeRabbitMQConnection()
        {
            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                UserName = _options.UserName,
                Password = _options.Password,
                Port = _options.Port,
                VirtualHost = _options.VirtualHost,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };

            _connection = await factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();

            // Declare the exchange
            await _channel.ExchangeDeclareAsync(_options.ExchangeName, ExchangeType.Fanout, durable: true);

            // Declare queue for email confirmation events
            var queueName = "userservice.email.confirmation";
            await _channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false);
            await _channel.QueueBindAsync(queueName, _options.ExchangeName, routingKey: "UserEmailConfirmationRequestedIntegrationEvent");

            // Set QoS to process one message at a time for better error handling
            await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

            _logger.LogInformation("EmailConfirmationEventConsumer initialized successfully. Queue: {QueueName}, Exchange: {ExchangeName}", 
                queueName, _options.ExchangeName);
        }

        private async Task ConsumeEvents(CancellationToken stoppingToken)
        {
            if (_channel == null)
            {
                _logger.LogError("RabbitMQ channel not initialized");
                return;
            }

            var queueName = "userservice.email.confirmation";
            var consumer = new AsyncEventingBasicConsumer(_channel);

            consumer.ReceivedAsync += async (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);

                _logger.LogDebug("Received message: {Message}", message);

                try
                {
                    // Check if this is an email confirmation event
                    if (ea.RoutingKey == "UserEmailConfirmationRequestedIntegrationEvent")
                    {
                        var emailConfirmationEvent = JsonSerializer.Deserialize<UserEmailConfirmationRequestedIntegrationEvent>(message, new JsonSerializerOptions
                        {
                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                            PropertyNameCaseInsensitive = true
                        });

                        if (emailConfirmationEvent != null)
                        {
                            await ProcessEmailConfirmationEventWithRetry(emailConfirmationEvent);
                        }
                    }

                    // Acknowledge the message after successful processing
                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing message, rejecting and requeuing: {Message}", message);
                    
                    // Check retry count and decide whether to requeue or dead letter
                    var shouldRequeue = await ShouldRequeueMessage(message, ex);
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: shouldRequeue);
                }
            };

            await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer);

            _logger.LogInformation("Started consuming email confirmation events from queue: {QueueName}", queueName);

            // Keep consuming until cancellation is requested
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }

        private async Task ProcessEmailConfirmationEventWithRetry(UserEmailConfirmationRequestedIntegrationEvent eventData)
        {
            const int maxRetries = 3;
            const int baseDelaySeconds = 2;

            for (int attempt = 0; attempt <= maxRetries; attempt++)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var handler = scope.ServiceProvider.GetRequiredService<UserEmailConfirmationRequestedEventHandler>();
                    
                    await handler.HandleAsync(eventData);
                    
                    _logger.LogInformation("Successfully processed email confirmation event for user {UserId} on attempt {Attempt}", 
                        eventData.UserId, attempt + 1);
                    return; // Success, exit retry loop
                }
                catch (Exception ex)
                {
                    if (attempt == maxRetries)
                    {
                        _logger.LogError(ex, "Failed to process email confirmation event for user {UserId} after {MaxRetries} attempts", 
                            eventData.UserId, maxRetries + 1);
                        throw; // Re-throw to trigger message rejection
                    }

                    var delay = TimeSpan.FromSeconds(baseDelaySeconds * Math.Pow(2, attempt)); // Exponential backoff
                    _logger.LogWarning(ex, "Attempt {Attempt} failed for email confirmation event for user {UserId}. Retrying in {Delay} seconds", 
                        attempt + 1, eventData.UserId, delay.TotalSeconds);
                    
                    await Task.Delay(delay);
                }
            }
        }

        private async Task<bool> ShouldRequeueMessage(string message, Exception exception)
        {
            try
            {
                var eventData = JsonSerializer.Deserialize<UserEmailConfirmationRequestedIntegrationEvent>(message, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    PropertyNameCaseInsensitive = true
                });

                if (eventData != null)
                {
                    // Don't requeue if we've already retried too many times
                    const int maxGlobalRetries = 5;
                    if (eventData.RetryCount >= maxGlobalRetries)
                    {
                        _logger.LogError("Message for user {UserId} has exceeded maximum retry count ({MaxRetries}), sending to dead letter", 
                            eventData.UserId, maxGlobalRetries);
                        return false; // Don't requeue, let it go to dead letter queue
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing message for retry decision, defaulting to no requeue");
                return false;
            }

            // Default to requeue for transient errors
            return true;
        }

        public override void Dispose()
        {
            try
            {
                _channel?.Dispose();
                _connection?.Dispose();
                _logger.LogInformation("EmailConfirmationEventConsumer disposed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing EmailConfirmationEventConsumer");
            }
            finally
            {
                base.Dispose();
            }
        }
    }
}