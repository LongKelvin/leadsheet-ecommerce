namespace OrderService.Domain.Events;

/// <summary>
/// Domain event representing an order payment confirmation.
/// Raised when Payment Service confirms payment success via integration event.
/// </summary>
public sealed record OrderPaidEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    public required Guid OrderId { get; init; }
    public required Guid? PaymentId { get; init; }
    public required DateTime PaidAt { get; init; }
}
