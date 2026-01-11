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
/// Background service that consumes FileUploadedIntegrationEvent from RabbitMQ.
/// Follows UserService pattern for event consumption.
/// </summary>
public class FileUploadedEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FileUploadedEventConsumer> _logger;
    private readonly RabbitMQOptions _options;
    private readonly ServiceBusOptions _serviceBusOptions;
    private IConnection _connection;
    private IChannel _channel;

    public FileUploadedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<FileUploadedEventConsumer> logger,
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
            _logger.LogInformation("Azure Service Bus is configured. RabbitMQ FileUploadedEventConsumer will not start.");
            return;
        }

        try
        {
            // Use RabbitMQOptions following UserService pattern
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

                    _logger.LogDebug("Received message: {Message}", message);

                    var integrationEvent = JsonSerializer.Deserialize<FileUploadedIntegrationEvent>(message, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        PropertyNameCaseInsensitive = true,
                        AllowTrailingCommas = true,
                        ReadCommentHandling = JsonCommentHandling.Skip
                    });

                    if (integrationEvent != null)
                    {
                        _logger.LogInformation("Successfully deserialized event: FileId={FileId}, EntityType={EntityType}, Purpose={Purpose}, UserId={UserId} (mapped from OwnerId={OwnerId})",
                            integrationEvent.FileId, integrationEvent.EntityType, integrationEvent.Purpose, integrationEvent.UserId, integrationEvent.OwnerId);

                        // Filter for leadsheet-related files only using constants
                        if (IsLeadSheetRelatedFile(integrationEvent))
                        {
                            using var scope = _serviceProvider.CreateScope();
                            var handler = scope.ServiceProvider.GetRequiredService<FileUploadedIntegrationEventHandler>();
                            await handler.HandleAsync(integrationEvent);

                            await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                            _logger.LogInformation("Successfully processed leadsheet file upload event for file {FileId} with purpose {Purpose}",
                                integrationEvent.FileId, integrationEvent.Purpose);
                        }
                        else
                        {
                            // Not a leadsheet file, acknowledge without processing
                            await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                            _logger.LogDebug("Ignoring non-leadsheet file upload event: FileId={FileId}, EntityType={EntityType}, Purpose={Purpose}, OwnerId={OwnerId}",
                                integrationEvent.FileId, integrationEvent.EntityType, integrationEvent.Purpose, integrationEvent.OwnerId);
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Failed to deserialize FileUploadedIntegrationEvent from message: {Message}", message);
                        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Error deserializing FileUploadedIntegrationEvent");
                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing FileUploadedIntegrationEvent");
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer);

            _logger.LogInformation("Started consuming FileUploadedIntegrationEvent from queue {QueueName}", queueName);

            // Keep service running
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in FileUploadedEventConsumer");
            throw;
        }
    }

    /// <summary>
    /// Filter for leadsheet-related files using constants following UserService pattern
    /// </summary>
    private static bool IsLeadSheetRelatedFile(FileUploadedIntegrationEvent @event)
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