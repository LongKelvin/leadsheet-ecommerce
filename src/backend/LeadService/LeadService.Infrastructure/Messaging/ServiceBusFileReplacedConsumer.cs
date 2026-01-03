using System.Text.Json;

using Azure.Messaging.ServiceBus;

using LeadService.Application.Constants;
using LeadService.Application.Events;
using LeadService.Application.Events.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes FileReplacedIntegrationEvent from Azure Service Bus.
/// Used in Azure deployments where RabbitMQ is not available.
/// </summary>
public class ServiceBusFileReplacedConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServiceBusFileReplacedConsumer> _logger;
    private readonly ServiceBusOptions _options;
    private ServiceBusClient? _client;
    private ServiceBusProcessor? _processor;

    public ServiceBusFileReplacedConsumer(
        IServiceProvider serviceProvider,
        ILogger<ServiceBusFileReplacedConsumer> logger,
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
            _logger.LogInformation("ServiceBus connection string not configured. ServiceBusFileReplacedConsumer will not start. Using RabbitMQ instead.");
            return;
        }

        try
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _processor = _client.CreateProcessor(_options.FileReplacedQueueName, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1,
                MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(5)
            });

            _processor.ProcessMessageAsync += ProcessMessageAsync;
            _processor.ProcessErrorAsync += ProcessErrorAsync;

            await _processor.StartProcessingAsync(stoppingToken);
            _logger.LogInformation("ServiceBusFileReplacedConsumer started. Listening on queue: {QueueName}", _options.FileReplacedQueueName);

            // Keep running until cancellation is requested
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during shutdown
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ServiceBusFileReplacedConsumer");
        }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var message = args.Message.Body.ToString();
        _logger.LogDebug("Received FileReplaced message from Service Bus: {Message}", message);

        try
        {
            // Check if this is a FileReplaced event by looking at eventType
            var eventData = JsonSerializer.Deserialize<JsonElement>(message);
            if (!eventData.TryGetProperty("eventType", out var eventTypeProperty) ||
                eventTypeProperty.GetString() != "FileReplaced")
            {
                // Not a FileReplaced event, acknowledge and skip
                await args.CompleteMessageAsync(args.Message);
                return;
            }

            var integrationEvent = JsonSerializer.Deserialize<FileReplacedIntegrationEvent>(message, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });

            if (integrationEvent != null)
            {
                _logger.LogInformation("Deserialized FileReplacedIntegrationEvent: OldFileId={OldFileId}, NewFileId={NewFileId}, EntityType={EntityType}, Purpose={Purpose}",
                    integrationEvent.OldFileId, integrationEvent.NewFileId, integrationEvent.EntityType, integrationEvent.Purpose);

                // Filter for leadsheet-related files only
                if (IsLeadSheetRelatedFile(integrationEvent))
                {
                    using var scope = _serviceProvider.CreateScope();
                    var handler = scope.ServiceProvider.GetRequiredService<FileReplacedIntegrationEventHandler>();
                    await handler.HandleAsync(integrationEvent);

                    _logger.LogInformation("Successfully processed leadsheet file replacement event: OldFileId={OldFileId} -> NewFileId={NewFileId}",
                        integrationEvent.OldFileId, integrationEvent.NewFileId);
                }
                else
                {
                    _logger.LogDebug("Ignoring non-leadsheet file replacement event: EntityType={EntityType}, Purpose={Purpose}",
                        integrationEvent.EntityType, integrationEvent.Purpose);
                }
            }

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing FileReplacedIntegrationEvent from Service Bus: {Message}", message);
            // Message will be retried based on Service Bus configuration
            await args.AbandonMessageAsync(args.Message);
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Service Bus error on queue {QueueName}: {ErrorSource}",
            _options.FileReplacedQueueName, args.ErrorSource);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Filter for leadsheet-related files using constants
    /// </summary>
    private static bool IsLeadSheetRelatedFile(FileReplacedIntegrationEvent @event)
    {
        return FileConstants.ServiceBoundaries.ShouldProcessInLeadService(@event.EntityType, @event.Purpose) &&
               @event.UserId != Guid.Empty;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("ServiceBusFileReplacedConsumer stopping");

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
