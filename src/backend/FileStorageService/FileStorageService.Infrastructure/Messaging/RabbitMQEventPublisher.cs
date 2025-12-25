using System.Text;
using System.Text.Json;
using FileStorageService.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace FileStorageService.Infrastructure.Messaging;

public class RabbitMQEventPublisher : IEventPublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly ILogger<RabbitMQEventPublisher> _logger;
    private readonly string _exchangeName;
    private bool _disposed = false;

    // FIXED: Use IConnection from DI instead of creating new one
    public RabbitMQEventPublisher(
        IConnection connection,
        RabbitMQOptions options,
        ILogger<RabbitMQEventPublisher> logger)
    {
        _logger = logger;

        // Log the options to verify they're correct
        _logger.LogInformation(
            "[PUBLISHER INIT] RabbitMQ Options - Host: {Host}, Port: {Port}, User: {User}, Exchange: {Exchange}",
            options.HostName, options.Port, options.UserName, options.ExchangeName);

        // Use the injected connection instead of creating new one
        _connection = connection;
        _channel = connection.CreateChannelAsync().GetAwaiter().GetResult();
        _exchangeName = options.ExchangeName;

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
                // DON'T dispose connection - it's a singleton from DI
                // _connection?.Dispose();  // REMOVED
            }

            _disposed = true;
        }
    }
}