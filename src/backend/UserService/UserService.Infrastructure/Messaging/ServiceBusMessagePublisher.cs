using System.Text;
using System.Text.Json;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using UserService.Application.Interfaces;
using UserService.Infrastructure.Configuration;

namespace UserService.Infrastructure.Messaging;

/// <summary>
/// Azure Service Bus implementation of IMessagePublisher for publishing integration events.
/// </summary>
public sealed class ServiceBusMessagePublisher : IMessagePublisher, IAsyncDisposable
{
    private readonly ServiceBusClient? _client;
    private readonly ILogger<ServiceBusMessagePublisher> _logger;
    private readonly ServiceBusOptions _options;
    private bool _disposed = false;

    public ServiceBusMessagePublisher(
        IOptions<ServiceBusOptions> options,
        ILogger<ServiceBusMessagePublisher> logger)
    {
        _logger = logger;
        _options = options.Value;

        if (string.IsNullOrEmpty(_options.ConnectionString))
        {
            _logger.LogWarning("Service Bus connection string not configured. ServiceBusMessagePublisher will operate in degraded mode");
            return;
        }

        try
        {
            _client = new ServiceBusClient(_options.ConnectionString);
            _logger.LogInformation("Azure Service Bus connection established successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to establish Azure Service Bus connection");
            // Don't throw - allow service to start even if Service Bus is unavailable
        }
    }

    public async Task PublishAsync<TMessage>(TMessage message) where TMessage : class
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(ServiceBusMessagePublisher));

        if (_client == null)
        {
            _logger.LogWarning("Azure Service Bus connection not available, skipping message publish for {MessageType}",
                message.GetType().Name);
            return;
        }

        // Determine queue name based on message type
        var queueName = GetQueueNameForMessageType(message);
        if (string.IsNullOrEmpty(queueName))
        {
            _logger.LogWarning("No queue configured for message type {MessageType}, skipping publish",
                message.GetType().Name);
            return;
        }

        try
        {
            await using var sender = _client.CreateSender(queueName);

            var messageBody = JsonSerializer.Serialize(message, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var serviceBusMessage = new ServiceBusMessage(Encoding.UTF8.GetBytes(messageBody))
            {
                ContentType = "application/json",
                MessageId = Guid.NewGuid().ToString(),
                Subject = message.GetType().Name
            };

            // Add custom properties
            serviceBusMessage.ApplicationProperties.Add("MessageType", message.GetType().Name);
            serviceBusMessage.ApplicationProperties.Add("PublishedAt", DateTimeOffset.UtcNow.ToString("o"));

            await sender.SendMessageAsync(serviceBusMessage);

            _logger.LogInformation("Published message {MessageType} with ID {MessageId} to queue {QueueName}",
                message.GetType().Name, serviceBusMessage.MessageId, queueName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish message of type {MessageType} to queue {QueueName}",
                message.GetType().Name, queueName);
            throw;
        }
    }

    private string? GetQueueNameForMessageType<TMessage>(TMessage message) where TMessage : class
    {
        // Map message types to queue names
        var messageType = message.GetType().Name;

        return messageType switch
        {
            "UserEmailConfirmationRequestedIntegrationEvent" => _options.EmailConfirmationQueueName,
            "UserRegisteredIntegrationEvent" => _options.UserRegisteredQueueName,
            "UserProfileImageUpdatedEvent" => _options.FileUploadedQueueName,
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
                _logger.LogInformation("Azure Service Bus resources disposed");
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
