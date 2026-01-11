using System.Text;
using System.Text.Json;

using Azure.Messaging.ServiceBus;

using FileStorageService.Domain.Events;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Configuration;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FileStorageService.Infrastructure.Messaging;

/// <summary>
/// Azure Service Bus implementation of IEventPublisher for publishing file events.
/// Used when deployed to Azure (replaces RabbitMQ).
/// </summary>
public sealed class ServiceBusEventPublisher : IEventPublisher, IAsyncDisposable
{
    private readonly ServiceBusClient? _client;
    private readonly ILogger<ServiceBusEventPublisher> _logger;
    private readonly ServiceBusOptions _options;
    private bool _disposed = false;

    public ServiceBusEventPublisher(
        IOptions<ServiceBusOptions> options,
        ILogger<ServiceBusEventPublisher> logger)
    {
        _logger = logger;
        _options = options.Value;

        if (string.IsNullOrEmpty(_options.ConnectionString))
        {
            _logger.LogWarning("Service Bus connection string not configured. ServiceBusEventPublisher will operate in degraded mode");
            return;
        }

        try
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _logger.LogInformation("Azure Service Bus connection established successfully for FileStorageService");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to establish Azure Service Bus connection");
        }
    }

    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(ServiceBusEventPublisher));

        if (_client == null)
        {
            _logger.LogWarning("Azure Service Bus connection not available, skipping message publish for {EventType}",
                domainEvent.GetType().Name);
            return;
        }

        var queueName = GetQueueNameForEventType(domainEvent);
        if (string.IsNullOrEmpty(queueName))
        {
            _logger.LogWarning("No queue configured for event type {EventType}, skipping publish",
                domainEvent.GetType().Name);
            return;
        }

        try
        {
            await using var sender = _client.CreateSender(queueName);

            var messageBody = JsonSerializer.Serialize(domainEvent, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var serviceBusMessage = new ServiceBusMessage(Encoding.UTF8.GetBytes(messageBody))
            {
                ContentType = "application/json",
                MessageId = Guid.NewGuid().ToString(),
                Subject = domainEvent.GetType().Name
            };

            serviceBusMessage.ApplicationProperties.Add("MessageType", domainEvent.GetType().Name);
            serviceBusMessage.ApplicationProperties.Add("PublishedAt", DateTimeOffset.UtcNow.ToString("o"));
            serviceBusMessage.ApplicationProperties.Add("Source", "FileStorageService");

            await sender.SendMessageAsync(serviceBusMessage, cancellationToken);

            _logger.LogInformation("Published event {EventType} with ID {MessageId} to queue {QueueName}",
                domainEvent.GetType().Name, serviceBusMessage.MessageId, queueName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event of type {EventType} to queue {QueueName}",
                domainEvent.GetType().Name, queueName);
            throw;
        }
    }

    private string? GetQueueNameForEventType<TEvent>(TEvent domainEvent) where TEvent : class
    {
        var eventTypeName = domainEvent.GetType().Name;

        return eventTypeName switch
        {
            // Domain events
            nameof(FileUploadedEvent) => _options.FileUploadedQueueName,
            nameof(FileDeletedEvent) => _options.FileDeletedQueueName,
            nameof(FileReplacedEvent) => _options.FileReplacedQueueName,
            // Integration events (Application layer)
            "FileUploadedIntegrationEvent" => _options.FileUploadedQueueName,
            _ => null
        };
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        try
        {
            if (_client != null)
            {
                await _client.DisposeAsync();
                _logger.LogInformation("Azure Service Bus resources disposed for FileStorageService");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disposing Azure Service Bus resources");
        }
        finally
        {
            _disposed = true;
        }

        GC.SuppressFinalize(this);
    }
}
