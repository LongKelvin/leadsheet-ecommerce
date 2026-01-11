using System.Text.Json;
using Azure.Messaging.ServiceBus;
using FileDeliveryService.Application.Services;
using FileDeliveryService.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FileDeliveryService.Infrastructure.Messaging;

/// <summary>
/// Azure Service Bus event publisher for integration events.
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
            _logger.LogWarning("Service Bus not configured, ServiceBusEventPublisher will be inactive");
        }
    }

    /// <summary>
    /// Indicates whether Service Bus publishing is configured and available.
    /// </summary>
    public bool IsConfigured => _options.IsConfigured;

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        if (_client == null)
        {
            _logger.LogWarning("Service Bus client not configured, skipping event publish for {EventType}", typeof(TEvent).Name);
            return;
        }

        var eventName = typeof(TEvent).Name;
        var queueName = GetQueueNameForEvent(eventName);

        var sender = GetOrCreateSender(queueName);
        var message = JsonSerializer.Serialize(@event, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var serviceBusMessage = new ServiceBusMessage(message)
        {
            ContentType = "application/json",
            MessageId = Guid.NewGuid().ToString()
        };

        try
        {
            await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
            _logger.LogInformation("Published event {EventType} to queue {QueueName}", eventName, queueName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType} to queue {QueueName}", eventName, queueName);
            throw;
        }
    }

    private string GetQueueNameForEvent(string eventName)
    {
        // Map event types to queue names
        return eventName switch
        {
            "FileDeliveryPreparedIntegrationEvent" => _options.FileDeliveryPreparedQueueName,
            _ => throw new InvalidOperationException($"Unknown event type: {eventName}")
        };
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
    }
}
