using System.Text;
using System.Text.Json;
using NotificationService.Application.Handlers;
using NotificationService.Application.IntegrationEvents;
using NotificationService.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes FileDeliveryPrepared events from RabbitMQ.
/// Skipped when Azure Service Bus is configured.
/// </summary>
public sealed class FileDeliveryPreparedEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FileDeliveryPreparedEventConsumer> _logger;
    private readonly RabbitMQOptions _options;
    private readonly ServiceBusOptions _serviceBusOptions;
    private IConnection? _connection;
    private IChannel? _channel;

    public FileDeliveryPreparedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<FileDeliveryPreparedEventConsumer> logger,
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
        // Skip if Service Bus is configured
        if (_serviceBusOptions.IsConfigured)
        {
            _logger.LogInformation("Service Bus is configured, RabbitMQ FileDeliveryPreparedEventConsumer will not start");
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

            var exchangeName = _options.FileDeliveryExchange;
            var queueName = _options.FileDeliveryPreparedQueue;

            _logger.LogInformation(
                "Connecting to RabbitMQ: {HostName}:{Port}, Exchange: {ExchangeName}, Queue: {QueueName}",
                _options.HostName, _options.Port, exchangeName, queueName);

            // Declare exchange (create if doesn't exist)
            await _channel.ExchangeDeclareAsync(exchangeName, ExchangeType.Fanout, durable: true, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
            _logger.LogInformation("Exchange {ExchangeName} declared/verified", exchangeName);

            await _channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
            await _channel.QueueBindAsync(queueName, exchangeName, routingKey: "", cancellationToken: stoppingToken);

            // Set prefetch
            await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                var deliveryTag = ea.DeliveryTag;
                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);

                    _logger.LogDebug("Received FileDeliveryPrepared message: {Message}", message);

                    var integrationEvent = DeserializeMessage(message);

                    if (integrationEvent != null && integrationEvent.OrderId != Guid.Empty)
                    {
                        _logger.LogInformation(
                            "Deserialized FileDeliveryPrepared event: OrderId={OrderId}, BuyerEmail={BuyerEmail}",
                            integrationEvent.OrderId, integrationEvent.BuyerEmail);

                        using var scope = _serviceProvider.CreateScope();
                        var handler = scope.ServiceProvider.GetRequiredService<FileDeliveryPreparedEventHandler>();
                        await handler.HandleAsync(integrationEvent);

                        await _channel.BasicAckAsync(deliveryTag, multiple: false);
                        _logger.LogInformation(
                            "Successfully processed FileDeliveryPrepared event for Order {OrderId}",
                            integrationEvent.OrderId);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to deserialize FileDeliveryPrepared message: {Message}", message);
                        await _channel.BasicAckAsync(deliveryTag, multiple: false);
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Error deserializing FileDeliveryPrepared message");
                    await _channel.BasicAckAsync(deliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing FileDeliveryPrepared event");
                    await _channel.BasicNackAsync(deliveryTag, multiple: false, requeue: true);
                }
            };

            await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

            _logger.LogInformation("Started consuming FileDeliveryPrepared events from queue {QueueName}", queueName);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("FileDeliveryPreparedEventConsumer is stopping");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in FileDeliveryPreparedEventConsumer");
            throw;
        }
    }

    private FileDeliveryPreparedIntegrationEvent? DeserializeMessage(string message)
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
                return messageElement.Deserialize<FileDeliveryPreparedIntegrationEvent>(options);
            }

            return JsonSerializer.Deserialize<FileDeliveryPreparedIntegrationEvent>(message, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to deserialize FileDeliveryPrepared message");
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
