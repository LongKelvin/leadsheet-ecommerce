namespace OrderService.Domain.Events;

/// <summary>
/// Base interface for all domain events.
/// Domain events represent facts that have happened in the domain.
/// </summary>
public interface IDomainEvent
{
    /// <summary>
    /// Unique identifier for this event instance.
    /// </summary>
    Guid EventId { get; }

    /// <summary>
    /// When this event occurred.
    /// </summary>
    DateTime OccurredAt { get; }
}
