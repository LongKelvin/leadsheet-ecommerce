using System.Text;
using System.Text.Json;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using RabbitMQ.Client;

using UserService.Application.Interfaces;

namespace UserService.Infrastructure.Messaging;

/// <summary>
/// RabbitMQ implementation of IMessagePublisher for publishing integration events.
/// </summary>
public class RabbitMQMessagePublisher : IMessagePublisher, IDisposable
{
    private readonly IConnection? _connection;
    private readonly IChannel? _channel;
    private readonly ILogger<RabbitMQMessagePublisher> _logger;
    private readonly RabbitMQOptions _options;
    private bool _disposed = false;

    public RabbitMQMessagePublisher(IOptions<RabbitMQOptions> options, ILogger<RabbitMQMessagePublisher> logger)
    {
        _logger = logger;
        _options = options.Value;

        // Debug logging to see what values we're getting
        _logger.LogInformation("RabbitMQ Options Debug - Host: {Host}, Port: {Port}, User: {User}, Pass: {Pass}, Exchange: {Exchange}",
            _options.HostName, _options.Port, _options.UserName, 
            string.IsNullOrEmpty(_options.Password) ? "[EMPTY]" : "[SET]", _options.ExchangeName);

        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            UserName = _options.UserName,
            Password = _options.Password,
            Port = _options.Port,
            VirtualHost = _options.VirtualHost,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
        };

        try
        {
            _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
            _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();

            // Declare exchange using configuration
            _channel.ExchangeDeclareAsync(_options.ExchangeName, ExchangeType.Fanout, durable: true)
                .GetAwaiter().GetResult();

            _logger.LogInformation("RabbitMQ connection established successfully to {HostName}:{Port}, Exchange: {ExchangeName}",
                _options.HostName, _options.Port, _options.ExchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to establish RabbitMQ connection to {HostName}:{Port}",
                _options.HostName, _options.Port);
            // Don't throw - allow service to start even if RabbitMQ is unavailable
        }
    }

    public async Task PublishAsync<TMessage>(TMessage message) where TMessage : class
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RabbitMQMessagePublisher));

        if (_channel == null || _connection == null || !_connection.IsOpen)
        {
            _logger.LogWarning("RabbitMQ connection not available, skipping message publish");
            return;
        }

        try
        {
            var routingKey = message.GetType().Name;
            var messageBody = JsonSerializer.Serialize(message, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            var body = Encoding.UTF8.GetBytes(messageBody);

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                MessageId = Guid.NewGuid().ToString(),
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
                Type = message.GetType().Name
            };

            await _channel.BasicPublishAsync(
                exchange: _options.ExchangeName,
                routingKey: routingKey,
                mandatory: false,
                basicProperties: properties,
                body: body);

            _logger.LogInformation("Published message {MessageType} with ID {MessageId} to exchange {ExchangeName}",
                message.GetType().Name, properties.MessageId, _options.ExchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish message of type {MessageType}",
                message.GetType().Name);
            throw;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        try
        {
            _channel?.Dispose();
            _connection?.Dispose();
            _logger.LogInformation("RabbitMQ resources disposed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disposing RabbitMQ resources");
        }
        finally
        {
            _disposed = true;
        }

        GC.SuppressFinalize(this);
    }
}
