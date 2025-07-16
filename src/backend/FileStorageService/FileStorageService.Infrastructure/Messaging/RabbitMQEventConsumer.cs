using System.Text;
using System.Text.Json;

using FileStorageService.Domain.Interfaces;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FileStorageService.Infrastructure.Messaging;

public class RabbitMQEventConsumer : IEventConsumer, IDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly ILogger<RabbitMQEventConsumer> _logger;
    private readonly string _exchangeName;
    private bool _disposed = false;

    public RabbitMQEventConsumer(IOptions<RabbitMQOptions> options, ILogger<RabbitMQEventConsumer> logger)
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

    public async Task SubscribeAsync<TEvent>(Func<TEvent, Task> handler, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        if (_disposed)
            ObjectDisposedException.ThrowIf(_disposed, nameof(RabbitMQEventConsumer));

#pragma warning disable S2139 // Exceptions should be either logged or rethrown but not both
        try
        {
            // Declare a temporary queue for this consumer
            var queueName = $"{typeof(TEvent).Name}_queue_{Guid.NewGuid()}";
            await _channel.QueueDeclareAsync(queueName, durable: false, exclusive: true, autoDelete: true, cancellationToken: cancellationToken);
            await _channel.QueueBindAsync(queueName, _exchangeName, "", cancellationToken: cancellationToken);

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);
                    var domainEvent = JsonSerializer.Deserialize<TEvent>(message);

                    if (domainEvent != null)
                    {
                        await handler(domainEvent);
                        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                        _logger.LogInformation("Processed event: {EventType}", typeof(TEvent).Name);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing event: {EventType}", typeof(TEvent).Name);
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer, cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to subscribe to event: {EventType}", typeof(TEvent).Name);
            throw;
        }
#pragma warning restore S2139 // Exceptions should be either logged or rethrown but not both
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