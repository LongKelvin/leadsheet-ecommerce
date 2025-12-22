using PaymentService.Domain.Enums;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Domain.Events;

/// <summary>
/// Domain event raised when a payment is successfully refunded.
/// Triggered after Stripe refund webhook confirmation.
/// </summary>
public sealed record PaymentRefundedEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    public required Guid PaymentId { get; init; }
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required PaymentProvider Provider { get; init; }
    public required Money Amount { get; init; }
    public required DateTime RefundedAt { get; init; }
    public required string ProviderPaymentId { get; init; }
    public required string ProviderRefundId { get; init; }
    public string? RefundReason { get; init; }
    public string? ProviderEventId { get; init; }
}
