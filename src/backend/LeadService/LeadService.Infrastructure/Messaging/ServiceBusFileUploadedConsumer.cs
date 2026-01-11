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
/// Background service that consumes FileUploadedIntegrationEvent from Azure Service Bus.
/// Used in Azure deployments where RabbitMQ is not available.
/// </summary>
public class ServiceBusFileUploadedConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServiceBusFileUploadedConsumer> _logger;
    private readonly ServiceBusOptions _options;
    private ServiceBusClient? _client;
    private ServiceBusProcessor? _processor;

    public ServiceBusFileUploadedConsumer(
        IServiceProvider serviceProvider,
        ILogger<ServiceBusFileUploadedConsumer> logger,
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
            _logger.LogInformation("ServiceBus connection string not configured. ServiceBusFileUploadedConsumer will not start. Using RabbitMQ instead.");
            return;
        }

        try
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _processor = _client.CreateProcessor(_options.FileUploadedQueueName, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1,
                MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(5)
            });

            _processor.ProcessMessageAsync += ProcessMessageAsync;
            _processor.ProcessErrorAsync += ProcessErrorAsync;

            await _processor.StartProcessingAsync(stoppingToken);
            _logger.LogInformation("ServiceBusFileUploadedConsumer started. Listening on queue: {QueueName}", _options.FileUploadedQueueName);

            // Keep running until cancellation is requested
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during shutdown
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ServiceBusFileUploadedConsumer");
        }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var message = args.Message.Body.ToString();
        _logger.LogDebug("Received FileUploaded message from Service Bus: {Message}", message);

        try
        {
            var integrationEvent = JsonSerializer.Deserialize<FileUploadedIntegrationEvent>(message, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });

            if (integrationEvent != null)
            {
                _logger.LogInformation("Deserialized FileUploadedIntegrationEvent: FileId={FileId}, EntityType={EntityType}, Purpose={Purpose}",
                    integrationEvent.FileId, integrationEvent.EntityType, integrationEvent.Purpose);

                // Filter for leadsheet-related files only
                if (IsLeadSheetRelatedFile(integrationEvent))
                {
                    using var scope = _serviceProvider.CreateScope();
                    var handler = scope.ServiceProvider.GetRequiredService<FileUploadedIntegrationEventHandler>();
                    await handler.HandleAsync(integrationEvent);

                    _logger.LogInformation("Successfully processed leadsheet file upload event for file {FileId} with purpose {Purpose}",
                        integrationEvent.FileId, integrationEvent.Purpose);
                }
                else
                {
                    _logger.LogDebug("Ignoring non-leadsheet file upload event: FileId={FileId}, EntityType={EntityType}, Purpose={Purpose}",
                        integrationEvent.FileId, integrationEvent.EntityType, integrationEvent.Purpose);
                }
            }

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing FileUploadedIntegrationEvent from Service Bus: {Message}", message);
            // Message will be retried based on Service Bus configuration
            await args.AbandonMessageAsync(args.Message);
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Service Bus error on queue {QueueName}: {ErrorSource}",
            _options.FileUploadedQueueName, args.ErrorSource);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Filter for leadsheet-related files using constants
    /// </summary>
    private static bool IsLeadSheetRelatedFile(FileUploadedIntegrationEvent @event)
    {
        return FileConstants.ServiceBoundaries.ShouldProcessInLeadService(@event.EntityType, @event.Purpose) &&
               @event.UserId != Guid.Empty;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("ServiceBusFileUploadedConsumer stopping");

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
