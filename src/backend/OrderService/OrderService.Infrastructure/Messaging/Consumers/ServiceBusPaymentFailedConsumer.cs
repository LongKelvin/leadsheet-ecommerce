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
/// Background service that consumes PaymentFailed events from Azure Service Bus.
/// Used in Azure deployments where RabbitMQ is not available.
/// </summary>
public class ServiceBusPaymentFailedConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServiceBusPaymentFailedConsumer> _logger;
    private readonly ServiceBusOptions _options;
    private ServiceBusClient? _client;
    private ServiceBusProcessor? _processor;

    public ServiceBusPaymentFailedConsumer(
        IServiceProvider serviceProvider,
        ILogger<ServiceBusPaymentFailedConsumer> logger,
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
            _logger.LogInformation("ServiceBus not configured. ServiceBusPaymentFailedConsumer will not start.");
            return;
        }

        try
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _processor = _client.CreateProcessor(_options.PaymentFailedQueueName, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1,
                MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(5)
            });

            _processor.ProcessMessageAsync += ProcessMessageAsync;
            _processor.ProcessErrorAsync += ProcessErrorAsync;

            await _processor.StartProcessingAsync(stoppingToken);
            _logger.LogInformation("ServiceBusPaymentFailedConsumer started. Listening on queue: {QueueName}", _options.PaymentFailedQueueName);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during shutdown
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ServiceBusPaymentFailedConsumer");
        }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var message = args.Message.Body.ToString();
        _logger.LogDebug("Received PaymentFailed message from Service Bus: {Message}", message);

        try
        {
            var integrationEvent = DeserializeMessage(message);

            if (integrationEvent != null && integrationEvent.OrderId != Guid.Empty)
            {
                _logger.LogInformation("Processing PaymentFailed event: OrderId={OrderId}, PaymentId={PaymentId}, Reason={Reason}",
                    integrationEvent.OrderId, integrationEvent.PaymentId, integrationEvent.Reason);

                using var scope = _serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<PaymentFailedEventHandler>();
                await handler.HandleAsync(integrationEvent);

                _logger.LogInformation("Successfully processed PaymentFailed event for Order {OrderId}", integrationEvent.OrderId);
            }

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing PaymentFailed event: {Message}", message);
            await args.AbandonMessageAsync(args.Message);
        }
    }

    private PaymentFailedIntegrationEvent? DeserializeMessage(string message)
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
                return messageElement.Deserialize<PaymentFailedIntegrationEvent>(options);
            }
            return JsonSerializer.Deserialize<PaymentFailedIntegrationEvent>(message, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to deserialize PaymentFailed message");
            return null;
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Service Bus error on queue {QueueName}: {ErrorSource}",
            _options.PaymentFailedQueueName, args.ErrorSource);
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
