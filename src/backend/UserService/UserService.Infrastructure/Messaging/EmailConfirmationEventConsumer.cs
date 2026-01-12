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
    /// and processes them with retry logic using a two-tier retry strategy.
    /// 
    /// Retry Strategy:
    /// 1. Local Retries (MAX_LOCAL_RETRIES): Immediate retries with exponential backoff within the same message processing attempt.
    ///    These handle transient errors quickly without requeuing the message.
    /// 2. Global Retries (MAX_GLOBAL_RETRIES): Message requeue-based retries tracked via the event's RetryCount property.
    ///    These handle more persistent issues by sending the message back to RabbitMQ for reprocessing after local retries are exhausted.
    /// 
    /// Total maximum attempts = (MAX_LOCAL_RETRIES + 1) × (MAX_GLOBAL_RETRIES + 1)
    /// Example: With local=3 and global=5, a message can be attempted up to 4 × 6 = 24 times before being sent to dead letter queue.
    /// </summary>
    public class EmailConfirmationEventConsumer : BackgroundService
    {
        // Retry configuration constants
        private const int MAX_LOCAL_RETRIES = 3;
        private const int MAX_GLOBAL_RETRIES = 5;
        private const int BASE_DELAY_SECONDS = 2;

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
            // Retry connection with exponential backoff to handle infrastructure startup delays
            const int maxConnectionRetries = 10;
            const int baseDelaySeconds = 5;
            
            for (int attempt = 1; attempt <= maxConnectionRetries; attempt++)
            {
                try
                {
                    await InitializeRabbitMQConnection();
                    _logger.LogInformation("RabbitMQ connection established on attempt {Attempt}", attempt);
                    break;
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    if (attempt == maxConnectionRetries)
                    {
                        _logger.LogWarning(ex, "Failed to connect to RabbitMQ after {MaxRetries} attempts. EmailConfirmationEventConsumer will operate in degraded mode", maxConnectionRetries);
                        return; // Exit gracefully instead of crashing the host
                    }
                    
                    var delay = TimeSpan.FromSeconds(baseDelaySeconds * Math.Pow(2, attempt - 1));
                    _logger.LogWarning(ex, "Failed to connect to RabbitMQ (attempt {Attempt}/{MaxRetries}). Retrying in {Delay} seconds", 
                        attempt, maxConnectionRetries, delay.TotalSeconds);
                    
                    try
                    {
                        await Task.Delay(delay, stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        return;
                    }
                }
            }
            
            try
            {
                await ConsumeEvents(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error in EmailConfirmationEventConsumer message processing");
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

        /// <summary>
        /// Processes email confirmation event with local retry logic.
        /// Uses exponential backoff to handle transient errors without requeuing the message.
        /// If all local retries fail, the exception is thrown to trigger message requeue (global retry).
        /// </summary>
        private async Task ProcessEmailConfirmationEventWithRetry(UserEmailConfirmationRequestedIntegrationEvent eventData)
        {
            for (int attempt = 0; attempt <= MAX_LOCAL_RETRIES; attempt++)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var handler = scope.ServiceProvider.GetRequiredService<UserEmailConfirmationRequestedEventHandler>();
                    
                    await handler.HandleAsync(eventData);
                    
                    _logger.LogInformation("Successfully processed email confirmation event for user {UserId} on local attempt {Attempt} (global attempt {GlobalAttempt})", 
                        eventData.UserId, attempt + 1, eventData.RetryCount + 1);
                    return; // Success, exit retry loop
                }
                catch (Exception ex)
                {
                    if (attempt == MAX_LOCAL_RETRIES)
                    {
                        _logger.LogError(ex, "Failed to process email confirmation event for user {UserId} after {MaxRetries} local attempts (global attempt {GlobalAttempt})", 
                            eventData.UserId, MAX_LOCAL_RETRIES + 1, eventData.RetryCount + 1);
                        throw; // Re-throw to trigger message rejection and global retry
                    }

                    var delay = TimeSpan.FromSeconds(BASE_DELAY_SECONDS * Math.Pow(2, attempt)); // Exponential backoff
                    _logger.LogWarning(ex, "Local attempt {Attempt}/{MaxAttempts} failed for email confirmation event for user {UserId}. Retrying in {Delay} seconds", 
                        attempt + 1, MAX_LOCAL_RETRIES + 1, eventData.UserId, delay.TotalSeconds);
                    
                    await Task.Delay(delay);
                }
            }
        }

        /// <summary>
        /// Determines whether a message should be requeued for global retry based on its retry count.
        /// Messages that exceed MAX_GLOBAL_RETRIES are sent to the dead letter queue instead of being requeued.
        /// This implements the global retry tier of our two-tier retry strategy.
        /// </summary>
        private Task<bool> ShouldRequeueMessage(string message, Exception exception)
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
                    if (eventData.RetryCount >= MAX_GLOBAL_RETRIES)
                    {
                        _logger.LogError("Message for user {UserId} has exceeded maximum global retry count ({MaxRetries}), sending to dead letter. Total processing attempts: {TotalAttempts}", 
                            eventData.UserId, MAX_GLOBAL_RETRIES, (eventData.RetryCount + 1) * (MAX_LOCAL_RETRIES + 1));
                        return Task.FromResult(false); // Don't requeue, let it go to dead letter queue
                    }
                    
                    _logger.LogInformation("Message for user {UserId} will be requeued for global retry {CurrentRetry}/{MaxRetries}", 
                        eventData.UserId, eventData.RetryCount + 1, MAX_GLOBAL_RETRIES);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing message for retry decision, defaulting to no requeue");
                return Task.FromResult(false);
            }

            // Default to requeue for transient errors
            return Task.FromResult(true);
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