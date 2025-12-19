namespace PaymentService.Domain.Events;

/// <summary>
/// Base interface for domain events.
/// Domain events capture important business occurrences within the payment aggregate.
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredAt { get; }
}
