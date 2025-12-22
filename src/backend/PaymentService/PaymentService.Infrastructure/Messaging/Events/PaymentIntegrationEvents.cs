using System.Text.Json.Serialization;

namespace PaymentService.Infrastructure.Messaging.Events;

/// <summary>
/// Integration event published when payment succeeds.
/// Consumed by OrderService to complete order fulfillment.
/// </summary>
public sealed record PaymentSucceededIntegrationEvent
{
    [JsonPropertyName("eventId")]
    public Guid EventId { get; init; } = Guid.NewGuid();

    [JsonPropertyName("occurredAt")]
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    [JsonPropertyName("paymentId")]
    public required Guid PaymentId { get; init; }

    [JsonPropertyName("orderId")]
    public required Guid OrderId { get; init; }

    [JsonPropertyName("userId")]
    public required Guid UserId { get; init; }

    [JsonPropertyName("provider")]
    public required string Provider { get; init; }

    [JsonPropertyName("amountInCents")]
    public required long AmountInCents { get; init; }

    [JsonPropertyName("currency")]
    public required string Currency { get; init; }

    [JsonPropertyName("paidAt")]
    public required DateTime PaidAt { get; init; }

    [JsonPropertyName("providerPaymentId")]
    public required string ProviderPaymentId { get; init; }
}

/// <summary>
/// Integration event published when payment fails.
/// Consumed by OrderService to mark order as failed.
/// </summary>
public sealed record PaymentFailedIntegrationEvent
{
    [JsonPropertyName("eventId")]
    public Guid EventId { get; init; } = Guid.NewGuid();

    [JsonPropertyName("occurredAt")]
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    [JsonPropertyName("paymentId")]
    public required Guid PaymentId { get; init; }

    [JsonPropertyName("orderId")]
    public required Guid OrderId { get; init; }

    [JsonPropertyName("userId")]
    public required Guid UserId { get; init; }

    [JsonPropertyName("provider")]
    public required string Provider { get; init; }

    [JsonPropertyName("reason")]
    public required string Reason { get; init; }

    [JsonPropertyName("providerErrorCode")]
    public string? ProviderErrorCode { get; init; }
}

/// <summary>
/// Integration event published when payment is refunded.
/// Consumed by OrderService to process refund and update order status.
/// </summary>
public sealed record PaymentRefundedIntegrationEvent
{
    [JsonPropertyName("eventId")]
    public Guid EventId { get; init; } = Guid.NewGuid();

    [JsonPropertyName("occurredAt")]
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    [JsonPropertyName("paymentId")]
    public required Guid PaymentId { get; init; }

    [JsonPropertyName("orderId")]
    public required Guid OrderId { get; init; }

    [JsonPropertyName("userId")]
    public required Guid UserId { get; init; }

    [JsonPropertyName("provider")]
    public required string Provider { get; init; }

    [JsonPropertyName("amountInCents")]
    public required long AmountInCents { get; init; }

    [JsonPropertyName("currency")]
    public required string Currency { get; init; }

    [JsonPropertyName("refundedAt")]
    public required DateTime RefundedAt { get; init; }

    [JsonPropertyName("providerPaymentId")]
    public required string ProviderPaymentId { get; init; }

    [JsonPropertyName("providerRefundId")]
    public required string ProviderRefundId { get; init; }

    [JsonPropertyName("refundReason")]
    public string? RefundReason { get; init; }
}
