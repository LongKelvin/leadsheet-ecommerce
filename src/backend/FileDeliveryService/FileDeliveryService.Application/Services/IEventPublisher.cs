namespace FileDeliveryService.Application.Services;

/// <summary>
/// Publisher for integration events.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : class;
}
