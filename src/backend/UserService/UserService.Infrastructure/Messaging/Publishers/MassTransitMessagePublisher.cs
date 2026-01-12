using MassTransit;
using Microsoft.Extensions.Logging;
using UserService.Application.Interfaces;

namespace UserService.Infrastructure.Messaging.Publishers;

/// <summary>
/// MassTransit implementation of IMessagePublisher.
/// Wraps MassTransit IBus to maintain Application layer abstraction.
/// Supports both RabbitMQ and Azure Service Bus through configuration.
/// </summary>
public class MassTransitMessagePublisher : IMessagePublisher
{
    private readonly IBus _bus;
    private readonly ILogger<MassTransitMessagePublisher> _logger;

    public MassTransitMessagePublisher(IBus bus, ILogger<MassTransitMessagePublisher> logger)
    {
        _bus = bus ?? throw new ArgumentNullException(nameof(bus));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task PublishAsync<TMessage>(TMessage message)
        where TMessage : class
    {
        try
        {
            await _bus.Publish(message);
            
            _logger.LogInformation(
                "Published message of type {MessageType}",
                typeof(TMessage).Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish message of type {MessageType}",
                typeof(TMessage).Name);
            throw;
        }
    }
}
