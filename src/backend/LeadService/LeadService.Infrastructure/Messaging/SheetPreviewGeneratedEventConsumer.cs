using System.Text;
using System.Text.Json;

using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes SheetPreviewGeneratedEvent from Python SheetImageService via RabbitMQ.
/// Processes thumbnail and preview URL updates for leadsheets after image processing completes.
/// </summary>
public class SheetPreviewGeneratedEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SheetPreviewGeneratedEventConsumer> _logger;
    private readonly SheetProcessingRabbitMQOptions _options;
    private readonly ServiceBusOptions _serviceBusOptions;
    private IConnection _connection;
    private IChannel _channel;

    public SheetPreviewGeneratedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<SheetPreviewGeneratedEventConsumer> logger,
        IOptions<SheetProcessingRabbitMQOptions> options,
        IOptions<ServiceBusOptions> serviceBusOptions)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
        _serviceBusOptions = serviceBusOptions.Value;
        _connection = null!;
        _channel = null!;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Skip RabbitMQ consumer if Azure Service Bus is configured
        if (_serviceBusOptions.IsConfigured)
        {
            _logger.LogInformation("Azure Service Bus is configured. RabbitMQ SheetPreviewGeneratedEventConsumer will not start.");
            return;
        }

        try
        {
            // Use RabbitMQOptions following existing pattern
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

            var exchangeName = _options.ExchangeName;
            var queueName = _options.QueueName;

            _logger.LogInformation("Connecting to RabbitMQ: {HostName}:{Port}, Exchange: {ExchangeName}, Queue: {QueueName}",
                _options.HostName, _options.Port, exchangeName, queueName);

            // Declare exchange as Fanout to match existing filestorage.events exchange type
            await _channel.ExchangeDeclareAsync(exchangeName, ExchangeType.Fanout, durable: true, autoDelete: false, arguments: null);

            await _channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

            // Bind queue to exchange (no routing key needed for Fanout exchange)
            await _channel.QueueBindAsync(queueName, exchangeName, routingKey: "");

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);

                    _logger.LogDebug("Received SheetPreviewGeneratedEvent message: {Message}", message);

                    var integrationEvent = JsonSerializer.Deserialize<SheetPreviewGeneratedEvent>(message, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        PropertyNameCaseInsensitive = true,
                        AllowTrailingCommas = true,
                        ReadCommentHandling = JsonCommentHandling.Skip
                    });

                    if (integrationEvent != null)
                    {
                        _logger.LogInformation("Successfully deserialized SheetPreviewGeneratedEvent: LeadsheetId={LeadsheetId}, ThumbnailFileId={ThumbnailFileId}, PreviewUrlCount={PreviewUrlCount}",
                            integrationEvent.LeadSheetId, integrationEvent.ThumbnailKey, integrationEvent.PreviewKeys?.Count ?? 0);

                        // Process the event using scoped handler
                        using var scope = _serviceProvider.CreateScope();
                        var handler = scope.ServiceProvider.GetRequiredService<SheetPreviewGeneratedEventHandler>();
                        await handler.HandleAsync(integrationEvent);

                        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                        _logger.LogInformation("Successfully processed SheetPreviewGeneratedEvent for leadsheet {LeadsheetId}",
                            integrationEvent.LeadSheetId);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to deserialize SheetPreviewGeneratedEvent from message: {Message}", message);
                        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Error deserializing SheetPreviewGeneratedEvent");
                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing SheetPreviewGeneratedEvent");
                    // Requeue on infrastructure errors for retry
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer);

            _logger.LogInformation("Started consuming SheetPreviewGeneratedEvent from queue {QueueName}", queueName);

            // Keep service running
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SheetPreviewGeneratedEventConsumer");
            throw;
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
