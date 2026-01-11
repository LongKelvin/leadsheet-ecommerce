using System.Text.Json;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using SheetImageProcessingService.Application.Interfaces;
using SheetImageProcessingService.Infrastructure.Configuration;

namespace SheetImageProcessingService.Infrastructure.Messaging;

/// <summary>
/// Azure Service Bus implementation of event publisher.
/// Publishes domain events to Service Bus queues.
/// </summary>
public class ServiceBusEventPublisher : IEventPublisher, IAsyncDisposable
{
    private readonly ServiceBusClient? _client;
    private readonly ServiceBusSender? _sender;
    private readonly ServiceBusOptions _options;
    private readonly ILogger<ServiceBusEventPublisher> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private bool _disposed = false;

    public ServiceBusEventPublisher(
        IOptions<ServiceBusOptions> options,
        ILogger<ServiceBusEventPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        if (string.IsNullOrEmpty(_options.ConnectionString))
        {
            _logger.LogWarning("ServiceBus connection string not configured. ServiceBusEventPublisher will not publish events");
            return;
        }

        try
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _sender = _client.CreateSender(_options.SheetPreviewGeneratedQueueName);

            _logger.LogInformation("ServiceBus event publisher initialized. Publishing to queue: {QueueName}",
                _options.SheetPreviewGeneratedQueueName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize ServiceBus event publisher");
            // Don't throw - allow service to start even if Service Bus is unavailable
        }
    }

    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(ServiceBusEventPublisher));

        if (_sender == null)
        {
            _logger.LogWarning("ServiceBus sender not available, skipping event publish for {EventType}", typeof(TEvent).Name);
            return;
        }

        try
        {
            var messageBody = JsonSerializer.Serialize(domainEvent, _jsonOptions);
            var message = new ServiceBusMessage(messageBody)
            {
                ContentType = "application/json",
                Subject = typeof(TEvent).Name,
                MessageId = Guid.NewGuid().ToString()
            };

            await _sender.SendMessageAsync(message, cancellationToken);

            _logger.LogInformation("Published event to ServiceBus: {EventType}, MessageId: {MessageId}",
                typeof(TEvent).Name, message.MessageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event to ServiceBus: {EventType}", typeof(TEvent).Name);
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            if (_sender != null)
            {
                await _sender.DisposeAsync();
            }

            if (_client != null)
            {
                await _client.DisposeAsync();
            }

            _disposed = true;
        }
    }
}
