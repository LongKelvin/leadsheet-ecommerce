using System.Text.Json;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using UserService.Application.Events;
using UserService.Application.Events.Handlers;
using UserService.Infrastructure.Configuration;

namespace UserService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes FileUploadedIntegrationEvent from Azure Service Bus.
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
        if (string.IsNullOrEmpty(_options.ConnectionString))
        {
            _logger.LogWarning("ServiceBus connection string not configured. ServiceBusFileUploadedConsumer will not start");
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
        _logger.LogDebug("Received message: {Message}", message);

        try
        {
            var integrationEvent = JsonSerializer.Deserialize<FileUploadedIntegrationEvent>(message, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            });

            if (integrationEvent != null && IsUserRelatedFile(integrationEvent))
            {
                using var scope = _serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<FileUploadedIntegrationEventHandler>();
                await handler.HandleAsync(integrationEvent);

                _logger.LogInformation("Successfully processed user file upload event for file {FileId} with purpose {Purpose}",
                    integrationEvent.FileId, integrationEvent.Purpose);
            }

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing FileUploadedIntegrationEvent: {Message}", message);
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

    private static bool IsUserRelatedFile(FileUploadedIntegrationEvent @event)
    {
        return @event.EntityType?.ToLowerInvariant() == "user" &&
               (@event.Purpose?.ToLowerInvariant() == "avatar" ||
                @event.Purpose?.ToLowerInvariant() == "audio" ||
                @event.Purpose?.ToLowerInvariant() == "temp") &&
               @event.OwnerId != Guid.Empty;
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
