namespace FileStorageService.Domain.Interfaces;

/// <summary>
/// Abstraction for consuming events from other services.
/// </summary>
public interface IEventConsumer
{
    Task SubscribeAsync<TEvent>(Func<TEvent, Task> handler, CancellationToken cancellationToken = default) where TEvent : class;
}
