using System.Text;
using System.Text.Json;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OrderService.Application.Services;
using OrderService.Infrastructure.Configuration;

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

    public RabbitMQEventPublisher(
        IOptions<RabbitMQOptions> options,
        ILogger<RabbitMQEventPublisher> logger,
        string exchangeName)
    {
        _logger = logger;
        _exchangeName = exchangeName;
        var opts = options.Value;

        // Skip RabbitMQ initialization if disabled (using Azure Service Bus instead)
        if (opts.HostName?.Equals("disabled", StringComparison.OrdinalIgnoreCase) == true)
        {
            _logger.LogInformation("RabbitMQ is disabled, using Azure Service Bus for messaging");
            _connection = null;
            return;
        }

        _logger.LogInformation(
            "Initializing RabbitMQEventPublisher - Host: {Host}, Port: {Port}, Exchange: {Exchange}",
            opts.HostName, opts.Port, _exchangeName);

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = opts.HostName!,
                UserName = opts.UserName,
                Password = opts.Password,
                Port = opts.Port,
                VirtualHost = opts.VirtualHost,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };

            _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult()!;
            if (_connection == null)
            {
                throw new InvalidOperationException("Failed to create RabbitMQ connection");
            }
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
