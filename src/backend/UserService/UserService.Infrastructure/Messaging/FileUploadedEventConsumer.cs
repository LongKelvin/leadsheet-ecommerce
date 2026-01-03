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

namespace UserService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes FileUploadedIntegrationEvent from RabbitMQ.
/// </summary>
public class FileUploadedEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FileUploadedEventConsumer> _logger;
    private readonly RabbitMQOptions _options;
    private IConnection _connection;
    private IChannel _channel;

    public FileUploadedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<FileUploadedEventConsumer> logger,
        IOptions<RabbitMQOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
        _connection = null!;
        _channel = null!;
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
                // Use RabbitMQOptions instead of manual configuration parsing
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
                _logger.LogInformation("RabbitMQ connection established on attempt {Attempt}", attempt);
                break;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                if (attempt == maxConnectionRetries)
                {
                    _logger.LogWarning(ex, "Failed to connect to RabbitMQ after {MaxRetries} attempts. FileUploadedEventConsumer will operate in degraded mode", maxConnectionRetries);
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
            // Use options for exchange and queue names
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
                // If exchange exists with different type, just verify it exists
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

                        // Filter for user-related files only
                        if (IsUserRelatedFile(integrationEvent))
                        {
                            using var scope = _serviceProvider.CreateScope();
                            var handler = scope.ServiceProvider.GetRequiredService<FileUploadedIntegrationEventHandler>();
                            await handler.HandleAsync(integrationEvent);

                            await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                            _logger.LogInformation("Successfully processed user file upload event for file {FileId} with purpose {Purpose}",
                                integrationEvent.FileId, integrationEvent.Purpose);
                        }
                        else
                        {
                            // Not a user file, acknowledge without processing
                            await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                            _logger.LogDebug("Ignoring non-user file upload event: FileId={FileId}, EntityType={EntityType}, Purpose={Purpose}, OwnerId={OwnerId}",
                                integrationEvent.FileId, integrationEvent.EntityType, integrationEvent.Purpose, integrationEvent.OwnerId);
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Failed to deserialize FileUploadedIntegrationEvent from message: {Message}", message);
                        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing FileUploadedIntegrationEvent");
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer);
            _logger.LogInformation("FileUploadedEventConsumer started and listening for user file events on queue {QueueName}", queueName);

            // Keep the service running
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Error in FileUploadedEventConsumer message processing");
        }
    }

    /// <summary>
    /// Gets configuration value supporting both direct values and double-indirection pattern.
    /// <summary>
    /// Determines if the file upload event is related to user files that UserService should handle.
    /// </summary>
    private static bool IsUserRelatedFile(FileUploadedIntegrationEvent @event)
    {
        // Only process files that belong to UserService boundary
        return @event.EntityType?.ToLowerInvariant() == "user" &&
               (@event.Purpose?.ToLowerInvariant() == "avatar" ||
                @event.Purpose?.ToLowerInvariant() == "audio" ||
                @event.Purpose?.ToLowerInvariant() == "temp") &&
               @event.OwnerId != Guid.Empty;  // Ensure valid owner ID (maps to user ID in our context)
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("FileUploadedEventConsumer stopping");

        try
        {
            if (_channel != null)
            {
                await _channel.CloseAsync();
                _channel.Dispose();
            }

            if (_connection != null)
            {
                await _connection.CloseAsync();
                _connection.Dispose();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping FileUploadedEventConsumer");
        }

        await base.StopAsync(cancellationToken);
    }
}