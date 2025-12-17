using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using OrderService.Application.Services;
using RabbitMQ.Client;

namespace OrderService.Infrastructure.Services;

/// <summary>
/// RabbitMQ event publisher for integration events.
/// </summary>
public sealed class RabbitMQEventPublisher : IEventPublisher
{
    private readonly IConnection? _connection;
    private readonly ILogger<RabbitMQEventPublisher> _logger;
    private readonly string _exchangeName;

    public RabbitMQEventPublisher(ILogger<RabbitMQEventPublisher> logger, string exchangeName)
    {
        _logger = logger;
        _exchangeName = exchangeName;
        // TODO: Initialize RabbitMQ connection when configuration is available
        _connection = null;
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
