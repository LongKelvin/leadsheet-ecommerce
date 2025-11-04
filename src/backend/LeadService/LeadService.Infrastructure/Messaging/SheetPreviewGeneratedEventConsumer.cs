using System.Text;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;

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
    private IConnection _connection;
    private IChannel _channel;

    public SheetPreviewGeneratedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<SheetPreviewGeneratedEventConsumer> logger,
        SheetProcessingRabbitMQOptions options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options;
        _connection = null!;
        _channel = null!;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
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

            // Declare exchange as Topic for selective routing
            try
            {
                await _channel.ExchangeDeclareAsync(exchangeName, ExchangeType.Topic, durable: true, autoDelete: false, arguments: null);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Exchange {ExchangeName} may already exist with different parameters, using passive declaration", exchangeName);
                await _channel.ExchangeDeclarePassiveAsync(exchangeName);
            }

            await _channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
            
            // Bind to specific routing key for sheet preview events
            await _channel.QueueBindAsync(queueName, exchangeName, routingKey: "sheet.preview.generated");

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
                        _logger.LogInformation("Successfully deserialized SheetPreviewGeneratedEvent: LeadsheetId={LeadsheetId}, Success={Success}, ThumbnailFileId={ThumbnailFileId}, PreviewUrlCount={PreviewUrlCount}",
                            integrationEvent.LeadsheetId, integrationEvent.Success, integrationEvent.ThumbnailFileId, integrationEvent.PreviewUrls?.Count ?? 0);

                        // Process the event using scoped handler
                        using var scope = _serviceProvider.CreateScope();
                        var handler = scope.ServiceProvider.GetRequiredService<SheetPreviewGeneratedEventHandler>();
                        await handler.HandleAsync(integrationEvent);

                        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                        _logger.LogInformation("Successfully processed SheetPreviewGeneratedEvent for leadsheet {LeadsheetId}",
                            integrationEvent.LeadsheetId);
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

            _logger.LogInformation("Started consuming SheetPreviewGeneratedEvent from queue {QueueName} with routing key 'sheet.preview.generated'", queueName);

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
