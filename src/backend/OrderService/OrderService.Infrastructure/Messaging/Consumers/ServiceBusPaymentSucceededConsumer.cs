using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Infrastructure.Configuration;
using OrderService.Infrastructure.Messaging.Events;
using OrderService.Infrastructure.Messaging.Handlers;

namespace OrderService.Infrastructure.Messaging.Consumers;

/// <summary>
/// Background service that consumes PaymentSucceeded events from Azure Service Bus.
/// Used in Azure deployments where RabbitMQ is not available.
/// </summary>
public class ServiceBusPaymentSucceededConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServiceBusPaymentSucceededConsumer> _logger;
    private readonly ServiceBusOptions _options;
    private ServiceBusClient? _client;
    private ServiceBusProcessor? _processor;

    public ServiceBusPaymentSucceededConsumer(
        IServiceProvider serviceProvider,
        ILogger<ServiceBusPaymentSucceededConsumer> logger,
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
            _logger.LogInformation("ServiceBus not configured. ServiceBusPaymentSucceededConsumer will not start.");
            return;
        }

        try
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _processor = _client.CreateProcessor(_options.PaymentSucceededQueueName, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1,
                MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(5)
            });

            _processor.ProcessMessageAsync += ProcessMessageAsync;
            _processor.ProcessErrorAsync += ProcessErrorAsync;

            await _processor.StartProcessingAsync(stoppingToken);
            _logger.LogInformation("ServiceBusPaymentSucceededConsumer started. Listening on queue: {QueueName}", _options.PaymentSucceededQueueName);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during shutdown
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ServiceBusPaymentSucceededConsumer");
        }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var message = args.Message.Body.ToString();
        _logger.LogDebug("Received PaymentSucceeded message from Service Bus: {Message}", message);

        try
        {
            var integrationEvent = DeserializeMessage(message);

            if (integrationEvent != null && integrationEvent.OrderId != Guid.Empty)
            {
                _logger.LogInformation("Processing PaymentSucceeded event: OrderId={OrderId}, PaymentId={PaymentId}",
                    integrationEvent.OrderId, integrationEvent.PaymentId);

                using var scope = _serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<PaymentSucceededEventHandler>();
                await handler.HandleAsync(integrationEvent);

                _logger.LogInformation("Successfully processed PaymentSucceeded event for Order {OrderId}", integrationEvent.OrderId);
            }

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing PaymentSucceeded event: {Message}", message);
            await args.AbandonMessageAsync(args.Message);
        }
    }

    private PaymentSucceededIntegrationEvent? DeserializeMessage(string message)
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
                return messageElement.Deserialize<PaymentSucceededIntegrationEvent>(options);
            }
            return JsonSerializer.Deserialize<PaymentSucceededIntegrationEvent>(message, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to deserialize PaymentSucceeded message");
            return null;
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Service Bus error on queue {QueueName}: {ErrorSource}",
            _options.PaymentSucceededQueueName, args.ErrorSource);
        return Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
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
