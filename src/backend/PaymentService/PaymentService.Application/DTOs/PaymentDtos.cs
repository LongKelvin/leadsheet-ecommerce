using PaymentService.Domain.Enums;

namespace PaymentService.Application.DTOs;

/// <summary>
/// Request to create a payment for an order.
/// </summary>
public sealed record CreatePaymentRequest
{
    /// <summary>
    /// Order ID for which payment is being created.
    /// </summary>
    public required Guid OrderId { get; init; }

    /// <summary>
    /// User ID making the payment.
    /// </summary>
    public required Guid UserId { get; init; }

    /// <summary>
    /// Payment provider to use.
    /// </summary>
    public required string Provider { get; init; }

    /// <summary>
    /// Amount in smallest currency unit (cents for USD).
    /// Must be greater than zero - Payment Service does not handle $0 orders.
    /// </summary>
    public required long AmountInCents { get; init; }

    /// <summary>
    /// ISO 4217 currency code (e.g., "USD").
    /// </summary>
    public required string Currency { get; init; }

    /// <summary>
    /// Optional description for the payment.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Additional metadata for the payment.
    /// </summary>
    public Dictionary<string, string>? Metadata { get; init; }
}

/// <summary>
/// Response after creating a payment.
/// Contains provider-specific details for frontend to complete payment.
/// </summary>
public sealed record CreatePaymentResponse
{
    /// <summary>
    /// Internal payment ID.
    /// </summary>
    public required Guid PaymentId { get; init; }

    /// <summary>
    /// Order ID associated with this payment.
    /// </summary>
    public required Guid OrderId { get; init; }

    /// <summary>
    /// Payment provider used.
    /// </summary>
    public required string Provider { get; init; }

    /// <summary>
    /// Provider's payment ID (e.g., Stripe PaymentIntent ID).
    /// </summary>
    public required string ProviderPaymentId { get; init; }

    /// <summary>
    /// Client secret for frontend (Stripe) or approval URL (PayPal).
    /// </summary>
    public required string ClientSecret { get; init; }

    /// <summary>
    /// Current payment status.
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Amount in cents.
    /// </summary>
    public required long AmountInCents { get; init; }

    /// <summary>
    /// Currency code.
    /// </summary>
    public required string Currency { get; init; }

    /// <summary>
    /// Payment creation timestamp.
    /// </summary>
    public required DateTime CreatedAt { get; init; }
}

/// <summary>
/// Response for getting payment details.
/// </summary>
public sealed record PaymentResponse
{
    public required Guid PaymentId { get; init; }
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required string Provider { get; init; }
    public required string ProviderPaymentId { get; init; }
    public required long AmountInCents { get; init; }
    public required string Currency { get; init; }
    public required string Status { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? PaidAt { get; init; }
    public string? FailureReason { get; init; }
}

/// <summary>
/// Request to refund a payment.
/// </summary>
public sealed record RefundPaymentRequest
{
    /// <summary>
    /// Payment ID to refund.
    /// </summary>
    public required Guid PaymentId { get; init; }

    /// <summary>
    /// User requesting the refund.
    /// </summary>
    public required Guid UserId { get; init; }

    /// <summary>
    /// Optional reason for the refund.
    /// </summary>
    public string? Reason { get; init; }

    /// <summary>
    /// Optional idempotency key to prevent duplicate refunds.
    /// </summary>
    public string? IdempotencyKey { get; init; }
}

/// <summary>
/// Response after initiating a refund.
/// </summary>
public sealed record RefundPaymentResponse
{
    /// <summary>
    /// Payment ID that was refunded.
    /// </summary>
    public required Guid PaymentId { get; init; }

    /// <summary>
    /// Provider's refund ID (e.g., Stripe Refund ID).
    /// </summary>
    public required string ProviderRefundId { get; init; }

    /// <summary>
    /// Current payment status (should be Refunded).
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Amount refunded in cents.
    /// </summary>
    public required long AmountInCents { get; init; }

    /// <summary>
    /// Currency code.
    /// </summary>
    public required string Currency { get; init; }

    /// <summary>
    /// Refund timestamp.
    /// </summary>
    public required DateTime RefundedAt { get; init; }

    /// <summary>
    /// Reason for refund.
    /// </summary>
    public string? Reason { get; init; }
}

