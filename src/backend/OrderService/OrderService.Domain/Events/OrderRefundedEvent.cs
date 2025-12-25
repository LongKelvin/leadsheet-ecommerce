namespace OrderService.Domain.Events;

/// <summary>
/// Domain event representing an order refund.
/// Raised when Payment Service refunds a payment via integration event.
/// </summary>
public sealed record OrderRefundedEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    public required Guid OrderId { get; init; }
    public required Guid PaymentId { get; init; }
    public required DateTime RefundedAt { get; init; }
    public required string? RefundReason { get; init; }
}
