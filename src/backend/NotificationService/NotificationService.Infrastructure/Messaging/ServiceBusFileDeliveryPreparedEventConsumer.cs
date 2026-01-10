using System.Text.Json;
using Azure.Messaging.ServiceBus;
using NotificationService.Application.Handlers;
using NotificationService.Application.IntegrationEvents;
using NotificationService.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace NotificationService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes FileDeliveryPrepared events from Azure Service Bus.
/// Used in Azure deployments where Service Bus replaces RabbitMQ.
/// </summary>
public sealed class ServiceBusFileDeliveryPreparedEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServiceBusFileDeliveryPreparedEventConsumer> _logger;
    private readonly ServiceBusOptions _options;

    public ServiceBusFileDeliveryPreparedEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<ServiceBusFileDeliveryPreparedEventConsumer> logger,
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
            _logger.LogInformation("Service Bus not configured, ServiceBusFileDeliveryPreparedEventConsumer will not start");
            return;
        }

        _logger.LogInformation(
            "Starting ServiceBusFileDeliveryPreparedEventConsumer on queue {QueueName}",
            _options.FileDeliveryPreparedQueueName);

        await using var client = new ServiceBusClient(_options.ConnectionString);
        await using var processor = client.CreateProcessor(_options.FileDeliveryPreparedQueueName, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 1,
            PrefetchCount = 0
        });

        processor.ProcessMessageAsync += ProcessMessageAsync;
        processor.ProcessErrorAsync += ProcessErrorAsync;

        await processor.StartProcessingAsync(stoppingToken);

        _logger.LogInformation("ServiceBusFileDeliveryPreparedEventConsumer started processing");

        // Keep service running
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        try
        {
            var body = args.Message.Body.ToString();
            _logger.LogDebug("Received FileDeliveryPrepared message from Service Bus: {Message}", body);

            var integrationEvent = DeserializeMessage(body);

            if (integrationEvent != null && integrationEvent.OrderId != Guid.Empty)
            {
                _logger.LogInformation(
                    "Deserialized FileDeliveryPrepared event: OrderId={OrderId}, BuyerEmail={BuyerEmail}",
                    integrationEvent.OrderId, integrationEvent.BuyerEmail);

                using var scope = _serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<FileDeliveryPreparedEventHandler>();
                await handler.HandleAsync(integrationEvent);

                await args.CompleteMessageAsync(args.Message);
                _logger.LogInformation(
                    "Successfully processed FileDeliveryPrepared event for Order {OrderId}",
                    integrationEvent.OrderId);
            }
            else
            {
                _logger.LogWarning("Failed to deserialize FileDeliveryPrepared message: {Message}", body);
                await args.CompleteMessageAsync(args.Message);
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error deserializing FileDeliveryPrepared message");
            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing FileDeliveryPrepared event");
            // Will be redelivered automatically
            await args.AbandonMessageAsync(args.Message);
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception,
            "Service Bus error - Source: {Source}, EntityPath: {EntityPath}",
            args.ErrorSource, args.EntityPath);
        return Task.CompletedTask;
    }

    private FileDeliveryPreparedIntegrationEvent? DeserializeMessage(string message)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        try
        {
            using var doc = JsonDocument.Parse(message);

            if (doc.RootElement.TryGetProperty("message", out var messageElement))
            {
                return messageElement.Deserialize<FileDeliveryPreparedIntegrationEvent>(options);
            }

            return JsonSerializer.Deserialize<FileDeliveryPreparedIntegrationEvent>(message, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to deserialize FileDeliveryPrepared message");
            return null;
        }
    }
}
