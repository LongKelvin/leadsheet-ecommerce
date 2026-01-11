using System.Text;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;
using LeadService.Application.Constants;

namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes FileReplacedIntegrationEvent from RabbitMQ.
/// Follows the same pattern as FileUploadedEventConsumer.
/// </summary>
public class FileReplacedEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FileReplacedEventConsumer> _logger;
    private readonly RabbitMQOptions _options;
    private readonly ServiceBusOptions _serviceBusOptions;
    private IConnection _connection;
    private IChannel _channel;

    public FileReplacedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<FileReplacedEventConsumer> logger,
        IOptions<RabbitMQOptions> options,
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
            _logger.LogInformation("Azure Service Bus is configured. RabbitMQ FileReplacedEventConsumer will not start.");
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

            _connection = await factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();

            var exchangeName = _options.ExchangeName;
            var queueName = "leadservice.file.replaced"; // Different queue for file replacements

            _logger.LogInformation("Connecting to RabbitMQ for FileReplaced events: {HostName}:{Port}, Exchange: {ExchangeName}, Queue: {QueueName}",
                _options.HostName, _options.Port, exchangeName, queueName);

            // Declare exchange as fanout (passive=true to avoid type conflicts)
            try
            {
                await _channel.ExchangeDeclareAsync(exchangeName, ExchangeType.Fanout, durable: true, autoDelete: false, arguments: null);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Exchange {ExchangeName} may already exist with different parameters, using passive declaration", exchangeName);
                await _channel.ExchangeDeclarePassiveAsync(exchangeName);
            }

            await _channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
            await _channel.QueueBindAsync(queueName, exchangeName, routingKey: "");

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);

                    _logger.LogDebug("Received FileReplaced message: {Message}", message);

                    // Check if this is a FileReplaced event by looking at eventType
                    var eventData = JsonSerializer.Deserialize<JsonElement>(message);
                    if (eventData.TryGetProperty("eventType", out var eventTypeProperty) && 
                        eventTypeProperty.GetString() == "FileReplaced")
                    {
                        var integrationEvent = JsonSerializer.Deserialize<FileReplacedIntegrationEvent>(message, new JsonSerializerOptions
                        {
                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                            PropertyNameCaseInsensitive = true,
                            AllowTrailingCommas = true,
                            ReadCommentHandling = JsonCommentHandling.Skip
                        });

                        if (integrationEvent != null)
                        {
                            _logger.LogInformation("Successfully deserialized FileReplaced event: OldFileId={OldFileId}, NewFileId={NewFileId}, EntityType={EntityType}, Purpose={Purpose}",
                                integrationEvent.OldFileId, integrationEvent.NewFileId, integrationEvent.EntityType, integrationEvent.Purpose);

                            // Filter for leadsheet-related file replacements only
                            if (IsLeadSheetRelatedFile(integrationEvent))
                            {
                                using var scope = _serviceProvider.CreateScope();
                                var handler = scope.ServiceProvider.GetRequiredService<FileReplacedIntegrationEventHandler>();
                                await handler.HandleAsync(integrationEvent);

                                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                                _logger.LogInformation("Successfully processed leadsheet file replacement event: OldFileId={OldFileId} -> NewFileId={NewFileId}",
                                    integrationEvent.OldFileId, integrationEvent.NewFileId);
                            }
                            else
                            {
                                // Not a leadsheet file, acknowledge without processing
                                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                                _logger.LogDebug("Ignoring non-leadsheet file replacement event: EntityType={EntityType}, Purpose={Purpose}",
                                    integrationEvent.EntityType, integrationEvent.Purpose);
                            }
                        }
                        else
                        {
                            _logger.LogWarning("Failed to deserialize FileReplacedIntegrationEvent from message: {Message}", message);
                            await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                        }
                    }
                    else
                    {
                        // Not a FileReplaced event, ignore
                        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Error deserializing FileReplacedIntegrationEvent");
                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing FileReplacedIntegrationEvent");
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer);

            _logger.LogInformation("Started consuming FileReplacedIntegrationEvent from queue {QueueName}", queueName);

            // Keep service running
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in FileReplacedEventConsumer");
            throw;
        }
    }

    /// <summary>
    /// Filter for leadsheet-related files using constants
    /// </summary>
    private static bool IsLeadSheetRelatedFile(FileReplacedIntegrationEvent @event)
    {
        return FileConstants.ServiceBoundaries.ShouldProcessInLeadService(@event.EntityType, @event.Purpose) &&
               @event.UserId != Guid.Empty;
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}