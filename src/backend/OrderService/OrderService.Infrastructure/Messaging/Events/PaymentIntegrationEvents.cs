namespace OrderService.Infrastructure.Messaging.Events;

/// <summary>
/// Integration event published by PaymentService when payment succeeds.
/// Must match the JSON structure published by PaymentService.
/// </summary>
public sealed record PaymentSucceededIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public Guid PaymentId { get; init; }
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public string Provider { get; init; } = string.Empty;
    public long AmountInCents { get; init; }
    public string Currency { get; init; } = string.Empty;
    public DateTime PaidAt { get; init; }
    public string ProviderPaymentId { get; init; } = string.Empty;
}

/// <summary>
/// Integration event published by PaymentService when payment fails.
/// </summary>
public sealed record PaymentFailedIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public Guid PaymentId { get; init; }
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public string Provider { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string? ProviderErrorCode { get; init; }
}

/// <summary>
/// Integration event published by PaymentService when payment is refunded.
/// </summary>
public sealed record PaymentRefundedIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public Guid PaymentId { get; init; }
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public string Provider { get; init; } = string.Empty;
    public long AmountInCents { get; init; }
    public string Currency { get; init; } = string.Empty;
    public DateTime RefundedAt { get; init; }
    public string ProviderPaymentId { get; init; } = string.Empty;
    public string ProviderRefundId { get; init; } = string.Empty;
    public string? RefundReason { get; init; }
}
