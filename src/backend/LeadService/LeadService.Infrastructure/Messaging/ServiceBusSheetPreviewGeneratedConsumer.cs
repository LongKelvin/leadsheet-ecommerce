using System.Text.Json;

using Azure.Messaging.ServiceBus;

using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes SheetPreviewGeneratedEvent from Azure Service Bus.
/// Used in Azure deployments where RabbitMQ is not available.
/// Processes thumbnail and preview URL updates for leadsheets after image processing completes.
/// </summary>
public class ServiceBusSheetPreviewGeneratedConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServiceBusSheetPreviewGeneratedConsumer> _logger;
    private readonly ServiceBusOptions _options;
    private ServiceBusClient? _client;
    private ServiceBusProcessor? _processor;

    public ServiceBusSheetPreviewGeneratedConsumer(
        IServiceProvider serviceProvider,
        ILogger<ServiceBusSheetPreviewGeneratedConsumer> logger,
        IOptions<ServiceBusOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.IsConfigured)
        {
            _logger.LogInformation("ServiceBus connection string not configured. ServiceBusSheetPreviewGeneratedConsumer will not start. Using RabbitMQ instead.");
            return;
        }

        try
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _processor = _client.CreateProcessor(_options.SheetPreviewGeneratedQueueName, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1,
                MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(5)
            });

            _processor.ProcessMessageAsync += ProcessMessageAsync;
            _processor.ProcessErrorAsync += ProcessErrorAsync;

            await _processor.StartProcessingAsync(stoppingToken);
            _logger.LogInformation("ServiceBusSheetPreviewGeneratedConsumer started. Listening on queue: {QueueName}", _options.SheetPreviewGeneratedQueueName);

            // Keep running until cancellation is requested
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during shutdown
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ServiceBusSheetPreviewGeneratedConsumer");
        }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var message = args.Message.Body.ToString();
        _logger.LogDebug("Received SheetPreviewGenerated message from Service Bus: {Message}", message);

        try
        {
            var integrationEvent = JsonSerializer.Deserialize<SheetPreviewGeneratedEvent>(message, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });

            if (integrationEvent != null)
            {
                _logger.LogInformation("Deserialized SheetPreviewGeneratedEvent: LeadsheetId={LeadsheetId}, ThumbnailKey={ThumbnailKey}, PreviewUrlCount={PreviewUrlCount}",
                    integrationEvent.LeadSheetId, integrationEvent.ThumbnailKey, integrationEvent.PreviewKeys?.Count ?? 0);

                // Process the event using scoped handler
                using var scope = _serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<SheetPreviewGeneratedEventHandler>();
                await handler.HandleAsync(integrationEvent);

                _logger.LogInformation("Successfully processed SheetPreviewGeneratedEvent for leadsheet {LeadsheetId}",
                    integrationEvent.LeadSheetId);
            }

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing SheetPreviewGeneratedEvent from Service Bus: {Message}", message);
            // Message will be retried based on Service Bus configuration
            await args.AbandonMessageAsync(args.Message);
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Service Bus error on queue {QueueName}: {ErrorSource}",
            _options.SheetPreviewGeneratedQueueName, args.ErrorSource);
        return Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("ServiceBusSheetPreviewGeneratedConsumer stopping");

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
    }
}
