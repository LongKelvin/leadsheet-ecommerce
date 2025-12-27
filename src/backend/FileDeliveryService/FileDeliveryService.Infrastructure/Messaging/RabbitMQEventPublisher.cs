using System.Text;
using System.Text.Json;
using FileDeliveryService.Application.Services;
using FileDeliveryService.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace FileDeliveryService.Infrastructure.Messaging;

/// <summary>
/// RabbitMQ event publisher for integration events.
/// </summary>
public sealed class RabbitMQEventPublisher : IEventPublisher
{
    private readonly IConnection? _connection;
    private readonly ILogger<RabbitMQEventPublisher> _logger;
    private readonly string _exchangeName;

    public RabbitMQEventPublisher(
        IOptions<RabbitMQOptions> options,
        ILogger<RabbitMQEventPublisher> logger)
    {
        _logger = logger;
        var opts = options.Value;
        _exchangeName = opts.FileDeliveryExchange;

        _logger.LogInformation(
            "Initializing RabbitMQEventPublisher - Host: {Host}, Port: {Port}, Exchange: {Exchange}",
            opts.HostName, opts.Port, _exchangeName);

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = opts.HostName,
                UserName = opts.UserName,
                Password = opts.Password,
                Port = opts.Port,
                VirtualHost = opts.VirtualHost,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };

            _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
            _logger.LogInformation("RabbitMQ connection established successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize RabbitMQ connection. Event publishing will be disabled.");
            _connection = null;
        }
    }

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        if (_connection == null)
        {
            _logger.LogWarning("RabbitMQ connection not initialized, skipping event publish for {EventType}", typeof(TEvent).Name);
            return;
        }

        try
        {
            using var channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

            // Declare exchange
            await channel.ExchangeDeclareAsync(_exchangeName, ExchangeType.Fanout, durable: true, autoDelete: false, cancellationToken: cancellationToken);

            var eventName = typeof(TEvent).Name;
            var message = JsonSerializer.Serialize(@event, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var body = Encoding.UTF8.GetBytes(message);

            await channel.BasicPublishAsync(
                exchange: _exchangeName,
                routingKey: eventName,
                body: body,
                cancellationToken: cancellationToken);

            _logger.LogInformation("Published event {EventType} to exchange {Exchange}", eventName, _exchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType}", typeof(TEvent).Name);
            throw;
        }
    }
}
