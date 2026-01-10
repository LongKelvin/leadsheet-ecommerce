using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Infrastructure.Configuration;
using PaymentService.Infrastructure.Messaging.Events;

namespace PaymentService.Infrastructure.Messaging.Publishers;

/// <summary>
/// Publishes payment domain events to Azure Service Bus.
/// Used in Azure deployments where Service Bus replaces RabbitMQ.
/// </summary>
public class ServiceBusDomainEventPublisher : IAsyncDisposable
{
    private readonly ServiceBusOptions _options;
    private readonly ILogger<ServiceBusDomainEventPublisher> _logger;
    private readonly ServiceBusClient? _client;
    private readonly Dictionary<string, ServiceBusSender> _senders = new();
    private readonly object _sendersLock = new();
    private bool _disposed;

    public ServiceBusDomainEventPublisher(
        IOptions<ServiceBusOptions> options,
        ILogger<ServiceBusDomainEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;

        if (_options.IsConfigured)
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _logger.LogInformation("Azure Service Bus publisher initialized");
        }
    }

    /// <summary>
    /// Indicates whether Service Bus publishing is configured and available.
    /// </summary>
    public bool IsConfigured => _options.IsConfigured;

    /// <summary>
    /// Publishes a PaymentSucceeded event to Service Bus.
    /// </summary>
    public async Task PublishPaymentSucceededAsync(
        PaymentSucceededIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        await PublishAsync(
            _options.PaymentSucceededQueueName,
            integrationEvent,
            cancellationToken);
    }

    /// <summary>
    /// Publishes a PaymentFailed event to Service Bus.
    /// </summary>
    public async Task PublishPaymentFailedAsync(
        PaymentFailedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        await PublishAsync(
            _options.PaymentFailedQueueName,
            integrationEvent,
            cancellationToken);
    }

    /// <summary>
    /// Publishes a PaymentRefunded event to Service Bus.
    /// </summary>
    public async Task PublishPaymentRefundedAsync(
        PaymentRefundedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        await PublishAsync(
            _options.PaymentRefundedQueueName,
            integrationEvent,
            cancellationToken);
    }

    private async Task PublishAsync<T>(
        string queueName,
        T message,
        CancellationToken cancellationToken) where T : class
    {
        if (_client == null)
        {
            throw new InvalidOperationException("Service Bus client is not configured");
        }

        var sender = GetOrCreateSender(queueName);
        var messageBody = JsonSerializer.Serialize(message);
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
    }
}
