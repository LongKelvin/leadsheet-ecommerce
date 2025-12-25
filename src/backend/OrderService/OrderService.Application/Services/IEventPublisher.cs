namespace OrderService.Application.Services;

/// <summary>
/// Publisher for integration events to RabbitMQ.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : class;
}
