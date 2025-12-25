namespace OrderService.Domain.Events;

/// <summary>
/// Domain event representing order failure (payment declined, processing error, etc.).
/// </summary>
public sealed record OrderFailedEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    public required Guid OrderId { get; init; }
    public required string FailureReason { get; init; }
    public required DateTime FailedAt { get; init; }
}
