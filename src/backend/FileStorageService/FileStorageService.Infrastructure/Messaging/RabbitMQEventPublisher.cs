using System.Text;
using System.Text.Json;

using FileStorageService.Domain.Interfaces;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using RabbitMQ.Client;

namespace FileStorageService.Infrastructure.Messaging;

public class RabbitMQEventPublisher : IEventPublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly ILogger<RabbitMQEventPublisher> _logger;
    private readonly string _exchangeName;
    private bool _disposed = false;

    public RabbitMQEventPublisher(IOptions<RabbitMQOptions> options, ILogger<RabbitMQEventPublisher> logger)
    {
        _logger = logger;
        var factory = new ConnectionFactory
        {
            HostName = options.Value.HostName,
            UserName = options.Value.UserName,
            Password = options.Value.Password,
            Port = options.Value.Port,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
        };

        _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();
        _exchangeName = options.Value.ExchangeName;

        // Declare exchange
        _channel.ExchangeDeclareAsync(_exchangeName, ExchangeType.Fanout, durable: true)
            .GetAwaiter().GetResult();
    }

    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        if (_disposed)
            ObjectDisposedException.ThrowIf(_disposed, nameof(RabbitMQEventPublisher));

#pragma warning disable S2139 // Exceptions should be either logged or re-thrown but not both
        try
        {
            var message = JsonSerializer.Serialize(domainEvent);
            var body = Encoding.UTF8.GetBytes(message);

            await _channel.BasicPublishAsync(
                exchange: _exchangeName,
                routingKey: "",
                body: body,
                cancellationToken: cancellationToken);

            _logger.LogInformation("Published event to RabbitMQ: {EventType}", typeof(TEvent).Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event to RabbitMQ: {EventType}", typeof(TEvent).Name);
            throw;
        }
#pragma warning restore S2139 // Exceptions should be either logged or re-thrown but not both
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                // Dispose managed resources
                _channel?.Dispose();
                _connection?.Dispose();
            }

            _disposed = true;
        }
    }
}