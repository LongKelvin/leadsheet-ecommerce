using System.Text;
using System.Text.Json;

using MediatR;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using SheetImageProcessingService.Application.Features.ProcessSheetImage;
using SheetImageProcessingService.Infrastructure.Configuration;
using SheetImageProcessingService.Infrastructure.Messaging.Events;

namespace SheetImageProcessingService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes leadsheet file uploaded events from RabbitMQ.
/// </summary>
public class RabbitMQConsumerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly RabbitMQOptions _options;
    private readonly ILogger<RabbitMQConsumerService> _logger;
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly JsonSerializerOptions _jsonOptions;

    public RabbitMQConsumerService(
        IServiceProvider serviceProvider,
        IOptions<RabbitMQOptions> options,
        ILogger<RabbitMQConsumerService> logger)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _logger = logger;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RabbitMQ consumer service starting...");

        try
        {
            await InitializeRabbitMQAsync(stoppingToken);

            if (_channel != null)
            {
                await ConsumeMessagesAsync(stoppingToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error in RabbitMQ consumer service");
            throw;
        }
    }

    private async Task InitializeRabbitMQAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
            RequestedHeartbeat = TimeSpan.FromSeconds(60)
        };

        _connection = await factory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // Declare exchange
        await _channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        // Declare queue with DLX for failed messages
        var queueArgs = new Dictionary<string, object?>
        {
            { "x-dead-letter-exchange", $"{_options.ExchangeName}.dlx" },
            { "x-dead-letter-routing-key", $"{_options.QueueName}.failed" }
        };

        await _channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: queueArgs,
            cancellationToken: stoppingToken);

        // Bind queue to exchange
        await _channel.QueueBindAsync(
            queue: _options.QueueName,
            exchange: _options.ExchangeName,
            routingKey: _options.RoutingKey,
            arguments: null,
            cancellationToken: stoppingToken);

        // Set QoS to process one message at a time
        await _channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        _logger.LogInformation("RabbitMQ consumer initialized: Exchange={Exchange}, Queue={Queue}, RoutingKey={RoutingKey}",
            _options.ExchangeName, _options.QueueName, _options.RoutingKey);
    }

    private async Task ConsumeMessagesAsync(CancellationToken stoppingToken)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel!);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var messageId = ea.BasicProperties.MessageId ?? Guid.NewGuid().ToString();
            var eventType = ea.BasicProperties.Type ?? "Unknown";

            try
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);

                _logger.LogInformation("Received message: MessageId={MessageId}, Type={EventType}, DeliveryTag={DeliveryTag}",
                    messageId, eventType, ea.DeliveryTag);

                _logger.LogDebug("Message payload: {Payload}", message);

                // Deserialize event
                var uploadedEvent = JsonSerializer.Deserialize<LeadSheetFileUploadedEvent>(message, _jsonOptions);

                if (uploadedEvent == null)
                {
                    _logger.LogWarning("Failed to deserialize message: {Payload}", message);
                    await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                    return;
                }

                // Validate event
                if (!IsValidEvent(uploadedEvent))
                {
                    _logger.LogDebug("Ignoring non-leadsheet or invalid file event: EntityType={EntityType}, EntityId={EntityId}, FileId={FileId}, Purpose={Purpose}, ObjectKey={ObjectKey}",
                        uploadedEvent.EntityType, uploadedEvent.EntityId, uploadedEvent.FileId, uploadedEvent.Purpose, uploadedEvent.ObjectKey);
                    await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                    return;
                }

                // Process event
                var retryAttempt = GetRetryAttempt(ea.BasicProperties);
                await ProcessEventAsync(uploadedEvent, retryAttempt, stoppingToken);

                // Acknowledge successful processing
                await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, stoppingToken);

                _logger.LogInformation("Successfully processed message: MessageId={MessageId}, LeadSheetId={LeadSheetId}",
                    messageId, uploadedEvent.LeadSheetId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message: MessageId={MessageId}, Type={EventType}",
                    messageId, eventType);

                // Check retry count
                var retryAttempt = GetRetryAttempt(ea.BasicProperties);
                if (retryAttempt < _options.MaxRetryAttempts)
                {
                    // Requeue with delay
                    await RequeueMessageWithDelayAsync(ea, retryAttempt, stoppingToken);
                }
                else
                {
                    // Max retries exceeded - send to DLX
                    _logger.LogError("Max retry attempts exceeded for message: MessageId={MessageId}, Attempt={Attempt}",
                        messageId, retryAttempt);
                    await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                }
            }
        };

        if (_channel == null)
        {
            throw new InvalidOperationException("RabbitMQ channel is not initialized");
        }

        await _channel.BasicConsumeAsync(
            queue: _options.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation("RabbitMQ consumer started. Waiting for messages...");

        // Keep service running
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task ProcessEventAsync(
        LeadSheetFileUploadedEvent uploadedEvent,
        int retryAttempt,
        CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var command = new ProcessSheetImageCommand
        {
            LeadSheetId = uploadedEvent.LeadSheetId,
            OriginalObjectKey = uploadedEvent.ObjectKey,
            RetryAttempt = retryAttempt
        };

        var result = await mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Processing failed: {result.ErrorMessage}");
        }
    }

    private bool IsValidEvent(LeadSheetFileUploadedEvent uploadedEvent)
    {
        // Only process events for leadsheet entities with PDF files
        // Note: EntityType is "leadsheets" (plural) as defined in LeadService.Application.Constants.FileConstants
        return uploadedEvent.EntityType.Equals("leadsheets", StringComparison.OrdinalIgnoreCase)
            && uploadedEvent.EntityId != Guid.Empty
            && uploadedEvent.FileId != Guid.Empty
            && !string.IsNullOrWhiteSpace(uploadedEvent.ObjectKey)
            && uploadedEvent.ObjectKey.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
            && (uploadedEvent.Purpose.Equals("main", StringComparison.OrdinalIgnoreCase)
                || uploadedEvent.Purpose.Equals("watermarked", StringComparison.OrdinalIgnoreCase));
    }

    private int GetRetryAttempt(IReadOnlyBasicProperties properties)
    {
        if (properties.Headers != null && properties.Headers.TryGetValue("x-retry-count", out var retryObj))
        {
            return retryObj switch
            {
                int retryInt => retryInt,
                byte[] retryBytes => BitConverter.ToInt32(retryBytes, 0),
                _ => 0
            };
        }

        return 0;
    }

    private async Task RequeueMessageWithDelayAsync(
        BasicDeliverEventArgs ea,
        int currentRetryAttempt,
        CancellationToken cancellationToken)
    {
        var newRetryAttempt = currentRetryAttempt + 1;
        var delayMs = _options.InitialRetryDelayMs * (int)Math.Pow(2, newRetryAttempt); // Exponential backoff

        _logger.LogInformation("Requeuing message with delay: MessageId={MessageId}, Attempt={Attempt}, Delay={DelayMs}ms",
            ea.BasicProperties.MessageId, newRetryAttempt, delayMs);

        // Update retry count in headers
        var headers = ea.BasicProperties.Headers ?? new Dictionary<string, object?>();
        headers["x-retry-count"] = newRetryAttempt;

        var newProperties = new BasicProperties
        {
            Persistent = true,
            MessageId = ea.BasicProperties.MessageId,
            Type = ea.BasicProperties.Type,
            Headers = headers,
            DeliveryMode = DeliveryModes.Persistent
        };

        // Wait before requeuing
        await Task.Delay(delayMs, cancellationToken);

        // Republish to queue
        await _channel!.BasicPublishAsync(
            exchange: "",
            routingKey: _options.QueueName,
            mandatory: false,
            basicProperties: newProperties,
            body: ea.Body,
            cancellationToken: cancellationToken);

        // Acknowledge original message
        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("RabbitMQ consumer service stopping...");

        await base.StopAsync(cancellationToken);

        _channel?.Dispose();
        _connection?.Dispose();

        _logger.LogInformation("RabbitMQ consumer service stopped");
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
