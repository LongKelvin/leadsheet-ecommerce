namespace FileStorageService.Domain.Interfaces;

/// <summary>
/// Abstraction for publishing domain events (e.g., to RabbitMQ).
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default) where TEvent : class;
}
