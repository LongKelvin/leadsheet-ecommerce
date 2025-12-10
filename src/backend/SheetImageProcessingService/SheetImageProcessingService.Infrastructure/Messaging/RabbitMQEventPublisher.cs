using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using SheetImageProcessingService.Application.Interfaces;
using SheetImageProcessingService.Infrastructure.Configuration;

namespace SheetImageProcessingService.Infrastructure.Messaging;

/// <summary>
/// RabbitMQ implementation of event publisher.
/// Creates its own connection following the UserService pattern.
/// </summary>
public class RabbitMQEventPublisher : IEventPublisher, IDisposable
{
    private readonly IConnection? _connection;
    private readonly IChannel? _channel;
    private readonly ILogger<RabbitMQEventPublisher> _logger;
    private readonly RabbitMQOptions _options;
    private bool _disposed = false;

    public RabbitMQEventPublisher(
        IOptions<RabbitMQOptions> options,
        ILogger<RabbitMQEventPublisher> logger)
    {
        _logger = logger;
        _options = options.Value;

        _logger.LogInformation(
            "[PUBLISHER INIT] RabbitMQ Options - Host: {Host}, Port: {Port}, User: {User}, Exchange: {Exchange}",
            _options.HostName, _options.Port, _options.UserName, _options.ExchangeName);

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

            // Declare exchange (fanout for broadcasting)
            _channel.ExchangeDeclareAsync(_options.ExchangeName, ExchangeType.Fanout, durable: true)
                .GetAwaiter().GetResult();

            _logger.LogInformation(
                "RabbitMQ publisher connection established to {HostName}:{Port}, Exchange: {ExchangeName}",
                _options.HostName, _options.Port, _options.ExchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to establish RabbitMQ publisher connection to {HostName}:{Port}",
                _options.HostName, _options.Port);
            // Don't throw - allow service to start even if RabbitMQ is unavailable
        }
    }

    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RabbitMQEventPublisher));

        if (_channel == null || _connection == null || !_connection.IsOpen)
        {
            _logger.LogWarning("RabbitMQ connection not available, skipping event publish");
            return;
        }

        try
        {
            var message = JsonSerializer.Serialize(domainEvent, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            var body = Encoding.UTF8.GetBytes(message);

            await _channel.BasicPublishAsync(
                exchange: _options.ExchangeName,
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
                _channel?.Dispose();
                // Don't dispose connection - it's a singleton from DI
            }

            _disposed = true;
        }
    }
}
