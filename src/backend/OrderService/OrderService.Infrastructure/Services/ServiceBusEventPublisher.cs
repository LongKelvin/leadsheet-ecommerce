using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Application.IntegrationEvents;
using OrderService.Application.Services;
using OrderService.Infrastructure.Configuration;

namespace OrderService.Infrastructure.Services;

/// <summary>
/// Publishes integration events to Azure Service Bus.
/// Used in Azure deployments where Service Bus replaces RabbitMQ.
/// </summary>
public sealed class ServiceBusEventPublisher : IEventPublisher, IAsyncDisposable
{
    private readonly ServiceBusOptions _options;
    private readonly ILogger<ServiceBusEventPublisher> _logger;
    private readonly ServiceBusClient? _client;
    private readonly Dictionary<string, ServiceBusSender> _senders = new();
    private readonly object _sendersLock = new();
    private bool _disposed;

    public ServiceBusEventPublisher(
        IOptions<ServiceBusOptions> options,
        ILogger<ServiceBusEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;

        if (_options.IsConfigured)
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _logger.LogInformation("Azure Service Bus event publisher initialized");
        }
        else
        {
            _logger.LogWarning("Service Bus not configured, events will not be published");
        }
    }

    public async Task PublishAsync<T>(T integrationEvent, CancellationToken cancellationToken = default) where T : class
    {
        if (_client == null)
        {
            _logger.LogWarning("Service Bus client not configured, skipping event publish for {EventType}", typeof(T).Name);
            return;
        }

        // Determine queue name based on event type
        var queueName = integrationEvent switch
        {
            OrderPaidIntegrationEvent => "filedelivery-order-paid",
            // OrderCreatedIntegrationEvent is not sent to Service Bus in Azure (no consumers)
            // It's only used locally with RabbitMQ for testing/development
            _ => null
        };

        if (queueName == null)
        {
            _logger.LogInformation("Event type {EventType} not configured for Service Bus publishing, skipping", typeof(T).Name);
            return;
        }

        var sender = GetOrCreateSender(queueName);
        var messageBody = JsonSerializer.Serialize(integrationEvent, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        
        var serviceBusMessage = new ServiceBusMessage(messageBody)
        {
            ContentType = "application/json",
            MessageId = Guid.NewGuid().ToString()
        };

        try
        {
            await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
            _logger.LogInformation(
                "Published {EventType} to queue {QueueName}",
                typeof(T).Name,
                queueName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish {EventType} to queue {QueueName}",
                typeof(T).Name,
                queueName);
            throw;
        }
    }

    private ServiceBusSender GetOrCreateSender(string queueName)
    {
        lock (_sendersLock)
        {
            if (!_senders.TryGetValue(queueName, out var sender))
            {
                sender = _client!.CreateSender(queueName);
                _senders[queueName] = sender;
            }
            return sender;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        foreach (var sender in _senders.Values)
        {
            await sender.DisposeAsync();
        }
        _senders.Clear();

        if (_client != null)
        {
            await _client.DisposeAsync();
        }

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
