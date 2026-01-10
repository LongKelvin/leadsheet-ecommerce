using System.Text.Json;
using Azure.Messaging.ServiceBus;
using FileDeliveryService.Application.Handlers;
using FileDeliveryService.Application.IntegrationEvents;
using FileDeliveryService.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FileDeliveryService.Infrastructure.Messaging;

/// <summary>
/// Background service that consumes OrderPaid events from Azure Service Bus.
/// Used in Azure deployments where Service Bus replaces RabbitMQ.
/// </summary>
public sealed class ServiceBusOrderPaidEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServiceBusOrderPaidEventConsumer> _logger;
    private readonly ServiceBusOptions _options;

    public ServiceBusOrderPaidEventConsumer(
        IServiceProvider serviceProvider,
        ILogger<ServiceBusOrderPaidEventConsumer> logger,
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
            _logger.LogInformation("Service Bus not configured, ServiceBusOrderPaidEventConsumer will not start");
            return;
        }

        _logger.LogInformation(
            "Starting ServiceBusOrderPaidEventConsumer on queue {QueueName}",
            _options.OrderPaidQueueName);

        await using var client = new ServiceBusClient(_options.ConnectionString);
        await using var processor = client.CreateProcessor(_options.OrderPaidQueueName, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 1,
            PrefetchCount = 0
        });

        processor.ProcessMessageAsync += ProcessMessageAsync;
        processor.ProcessErrorAsync += ProcessErrorAsync;

        await processor.StartProcessingAsync(stoppingToken);

        _logger.LogInformation("ServiceBusOrderPaidEventConsumer started processing");

        // Keep service running
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        try
        {
            var body = args.Message.Body.ToString();
            _logger.LogDebug("Received OrderPaid message from Service Bus: {Message}", body);

            var integrationEvent = DeserializeMessage(body);

            if (integrationEvent != null && integrationEvent.OrderId != Guid.Empty)
            {
                _logger.LogInformation(
                    "Deserialized OrderPaid event: OrderId={OrderId}, UserId={UserId}",
                    integrationEvent.OrderId, integrationEvent.UserId);

                using var scope = _serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<OrderPaidEventHandler>();
                await handler.HandleAsync(integrationEvent);

                await args.CompleteMessageAsync(args.Message);
                _logger.LogInformation(
                    "Successfully processed OrderPaid event for Order {OrderId}",
                    integrationEvent.OrderId);
            }
            else
            {
                _logger.LogWarning("Failed to deserialize OrderPaid message or empty OrderId: {Message}", body);
                await args.CompleteMessageAsync(args.Message);
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error deserializing OrderPaid message");
            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing OrderPaid event");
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

    private OrderPaidIntegrationEvent? DeserializeMessage(string message)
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
            // Try to parse as envelope first
            using var doc = JsonDocument.Parse(message);

            if (doc.RootElement.TryGetProperty("message", out var messageElement))
            {
                return messageElement.Deserialize<OrderPaidIntegrationEvent>(options);
            }

            // Try direct deserialization
            return JsonSerializer.Deserialize<OrderPaidIntegrationEvent>(message, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to deserialize OrderPaid message");
            return null;
        }
    }
}
