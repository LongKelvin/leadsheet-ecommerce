namespace Shared.Messaging.Events;

/// <summary>
/// Event published when a payment has been successfully processed.
/// Published by PaymentService.
/// Consumed by OrderService.
/// </summary>
public record PaymentSucceededEvent
{
    public Guid PaymentId { get; init; }
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "USD";
    public string PaymentMethod { get; init; } = string.Empty;
    public string TransactionId { get; init; } = string.Empty;
    public DateTime ProcessedAt { get; init; }
}

/// <summary>
/// Event published when a payment has failed.
/// Published by PaymentService.
/// Consumed by OrderService.
/// </summary>
public record PaymentFailedEvent
{
    public Guid PaymentId { get; init; }
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string? ErrorCode { get; init; }
    public DateTime FailedAt { get; init; }
}

/// <summary>
/// Event published when a payment has been successfully refunded.
/// Published by PaymentService after Stripe refund confirmation.
/// Consumed by OrderService.
/// </summary>
public record PaymentRefundedEvent
{
    public Guid PaymentId { get; init; }
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public string Provider { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "USD";
    public DateTime RefundedAt { get; init; }
    public string ProviderPaymentId { get; init; } = string.Empty;
    public string ProviderRefundId { get; init; } = string.Empty;
    public string? RefundReason { get; init; }
    public string? ProviderEventId { get; init; }
}
