using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using OrderService.Infrastructure.Configuration;
using OrderService.Infrastructure.Messaging.Events;
using OrderService.Infrastructure.Messaging.Handlers;

namespace OrderService.Infrastructure.Messaging.Consumers;

/// <summary>
/// Background service that consumes PaymentRefunded events from RabbitMQ.
/// Follows the same pattern as LeadService and FileStorageService.
/// </summary>
public sealed class PaymentRefundedEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PaymentRefundedEventConsumer> _logger;
    private readonly RabbitMQOptions _options;
    private readonly ServiceBusOptions _serviceBusOptions;
    private IConnection? _connection;
    private IChannel? _channel;

    public PaymentRefundedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<PaymentRefundedEventConsumer> logger,
        IOptions<RabbitMQOptions> options,
        IOptions<ServiceBusOptions> serviceBusOptions)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
        _serviceBusOptions = serviceBusOptions.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Skip RabbitMQ consumer when Service Bus is configured (Azure deployment)
        if (_serviceBusOptions.IsConfigured)
        {
            _logger.LogInformation("Service Bus is configured. Skipping RabbitMQ PaymentRefundedEventConsumer.");
            return;
        }

        try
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

            _connection = await factory.CreateConnectionAsync(stoppingToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

            var exchangeName = _options.PaymentRefundedExchange;
            var queueName = _options.PaymentRefundedQueue;

            _logger.LogInformation(
                "Connecting to RabbitMQ: {HostName}:{Port}, Exchange: {ExchangeName}, Queue: {QueueName}",
                _options.HostName, _options.Port, exchangeName, queueName);

            // Declare exchange (passive to match existing MassTransit exchange)
            try
            {
                await _channel.ExchangeDeclarePassiveAsync(exchangeName, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Exchange {ExchangeName} not found, declaring as fanout", exchangeName);
                _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await _channel.ExchangeDeclareAsync(exchangeName, ExchangeType.Fanout, durable: true, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
            }

            await _channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
            await _channel.QueueBindAsync(queueName, exchangeName, routingKey: "", cancellationToken: stoppingToken);

            await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                var deliveryTag = ea.DeliveryTag;
                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);

                    _logger.LogDebug("Received PaymentRefunded message: {Message}", message);

                    var integrationEvent = DeserializeMessage(message);

                    if (integrationEvent != null && integrationEvent.OrderId != Guid.Empty)
                    {
                        _logger.LogInformation(
                            "Deserialized PaymentRefunded event: OrderId={OrderId}, PaymentId={PaymentId}",
                            integrationEvent.OrderId, integrationEvent.PaymentId);

                        using var scope = _serviceProvider.CreateScope();
                        var handler = scope.ServiceProvider.GetRequiredService<PaymentRefundedEventHandler>();
                        await handler.HandleAsync(integrationEvent);

                        await _channel.BasicAckAsync(deliveryTag, multiple: false);
                        _logger.LogInformation(
                            "Successfully processed PaymentRefunded event for Order {OrderId}",
                            integrationEvent.OrderId);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to deserialize PaymentRefunded message or empty OrderId: {Message}", message);
                        await _channel.BasicAckAsync(deliveryTag, multiple: false);
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Error deserializing PaymentRefunded message");
                    await _channel.BasicAckAsync(deliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing PaymentRefunded event");
                    await _channel.BasicNackAsync(deliveryTag, multiple: false, requeue: true);
                }
            };

            await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

            _logger.LogInformation("Started consuming PaymentRefunded events from queue {QueueName}", queueName);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("PaymentRefundedEventConsumer is stopping");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in PaymentRefundedEventConsumer");
            throw;
        }
    }

    private PaymentRefundedIntegrationEvent? DeserializeMessage(string message)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        try
        {
            using var doc = JsonDocument.Parse(message);
            
            if (doc.RootElement.TryGetProperty("message", out var messageElement))
            {
                return messageElement.Deserialize<PaymentRefundedIntegrationEvent>(options);
            }
            
            return JsonSerializer.Deserialize<PaymentRefundedIntegrationEvent>(message, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to deserialize PaymentRefunded message");
            return null;
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
