using System.Text.Json;

using Azure.Messaging.ServiceBus;

using MediatR;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using SheetImageProcessingService.Application.Features.ProcessSheetImage;
using SheetImageProcessingService.Infrastructure.Configuration;
using SheetImageProcessingService.Infrastructure.Messaging.Events;

namespace SheetImageProcessingService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes leadsheet file uploaded events from Azure Service Bus.
/// </summary>
public class ServiceBusConsumerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ServiceBusOptions _options;
    private readonly ILogger<ServiceBusConsumerService> _logger;
    private ServiceBusClient? _client;
    private ServiceBusProcessor? _processor;
    private readonly JsonSerializerOptions _jsonOptions;

    public ServiceBusConsumerService(
        IServiceProvider serviceProvider,
        IOptions<ServiceBusOptions> options,
        ILogger<ServiceBusConsumerService> logger)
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
        if (string.IsNullOrEmpty(_options.ConnectionString))
        {
            _logger.LogWarning("ServiceBus connection string not configured. ServiceBusConsumerService will not start");
            return;
        }

        _logger.LogInformation("ServiceBus consumer service starting...");

        try
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _processor = _client.CreateProcessor(_options.FileUploadedQueueName, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1,
                MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(5),
                PrefetchCount = 1
            });

            _processor.ProcessMessageAsync += ProcessMessageAsync;
            _processor.ProcessErrorAsync += ProcessErrorAsync;

            await _processor.StartProcessingAsync(stoppingToken);
            _logger.LogInformation("ServiceBus consumer started. Listening on queue: {QueueName}", _options.FileUploadedQueueName);

            // Keep service running
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during shutdown
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error in ServiceBus consumer service");
            throw;
        }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var message = args.Message.Body.ToString();
        var messageId = args.Message.MessageId;

        _logger.LogInformation("Received message: MessageId={MessageId}, DeliveryCount={DeliveryCount}",
            messageId, args.Message.DeliveryCount);

        _logger.LogDebug("Message payload: {Payload}", message);

        try
        {
            // Deserialize event
            var uploadedEvent = JsonSerializer.Deserialize<LeadSheetFileUploadedEvent>(message, _jsonOptions);

            if (uploadedEvent == null)
            {
                _logger.LogWarning("Failed to deserialize message: {Payload}", message);
                await args.DeadLetterMessageAsync(args.Message, "DeserializationFailed", "Could not deserialize message payload");
                return;
            }

            // Validate event - only process leadsheet PDF files
            if (!IsValidEvent(uploadedEvent))
            {
                _logger.LogDebug("Ignoring non-leadsheet or invalid file event: EntityType={EntityType}, EntityId={EntityId}, FileId={FileId}, Purpose={Purpose}, ObjectKey={ObjectKey}",
                    uploadedEvent.EntityType, uploadedEvent.EntityId, uploadedEvent.FileId, uploadedEvent.Purpose, uploadedEvent.ObjectKey);
                // Complete the message since we intentionally don't want to process it
                await args.CompleteMessageAsync(args.Message);
                return;
            }

            // Process event
            await ProcessEventAsync(uploadedEvent, args.Message.DeliveryCount, args.CancellationToken);

            // Acknowledge successful processing
            await args.CompleteMessageAsync(args.Message);

            _logger.LogInformation("Successfully processed message: MessageId={MessageId}, LeadSheetId={LeadSheetId}",
                messageId, uploadedEvent.LeadSheetId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message: MessageId={MessageId}", messageId);

            // Check if we've exceeded retry attempts
            if (args.Message.DeliveryCount >= _options.MaxRetryAttempts)
            {
                _logger.LogError("Max retry attempts exceeded for message: MessageId={MessageId}, DeliveryCount={DeliveryCount}",
                    messageId, args.Message.DeliveryCount);
                await args.DeadLetterMessageAsync(args.Message, "MaxRetriesExceeded", $"Failed after {args.Message.DeliveryCount} attempts: {ex.Message}");
            }
            else
            {
                // Abandon message to allow retry
                await args.AbandonMessageAsync(args.Message);
            }
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "ServiceBus error on queue {QueueName}: {ErrorSource}",
            _options.FileUploadedQueueName, args.ErrorSource);
        return Task.CompletedTask;
    }

    private async Task ProcessEventAsync(
        LeadSheetFileUploadedEvent uploadedEvent,
        int deliveryCount,
        CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var command = new ProcessSheetImageCommand
        {
            LeadSheetId = uploadedEvent.LeadSheetId,
            OriginalObjectKey = uploadedEvent.ObjectKey,
            RetryAttempt = deliveryCount - 1 // DeliveryCount starts at 1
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

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("ServiceBus consumer service stopping...");

        if (_processor != null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
            await _processor.DisposeAsync();
        }

        if (_client != null)
        {
            await _client.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);

        _logger.LogInformation("ServiceBus consumer service stopped");
    }
}
