using PaymentService.Domain.Enums;

namespace PaymentService.Application.Interfaces;

/// <summary>
/// Provider-agnostic payment gateway abstraction.
/// All payment providers must implement this interface.
/// Domain and Application layers depend ONLY on this interface, not on specific providers.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>
    /// The provider type this implementation supports.
    /// </summary>
    PaymentProvider ProviderType { get; }

    /// <summary>
    /// Creates a payment intent/order with the provider.
    /// Returns provider-specific payment ID and client secret for frontend.
    /// </summary>
    /// <param name="orderId">Internal order ID</param>
    /// <param name="userId">User making the payment</param>
    /// <param name="amountInCents">Amount in smallest currency unit</param>
    /// <param name="currency">ISO 4217 currency code</param>
    /// <param name="metadata">Additional metadata for the payment</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Provider payment result with ID and client secret</returns>
    Task<PaymentProviderResult> CreatePaymentAsync(
        Guid orderId,
        Guid userId,
        long amountInCents,
        string currency,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies webhook signature and parses the event.
    /// Critical for security - must verify that webhook came from the provider.
    /// </summary>
    /// <param name="requestBody">Raw webhook request body</param>
    /// <param name="signatureHeader">Signature header from provider</param>
    /// <param name="webhookSecret">Webhook signing secret</param>
    /// <returns>Parsed webhook event or null if invalid</returns>
    Task<PaymentWebhookEvent?> VerifyAndParseWebhookAsync(
        string requestBody,
        string signatureHeader,
        string webhookSecret,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Initiates a refund for a successful payment.
    /// </summary>
    /// <param name="providerPaymentId">Provider's payment ID to refund</param>
    /// <param name="amountInCents">Amount to refund in cents (null for full refund)</param>
    /// <param name="reason">Reason for refund</param>
    /// <param name="idempotencyKey">Optional idempotency key to prevent duplicate refunds</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Provider refund result</returns>
    Task<PaymentRefundResult> RefundAsync(
        string providerPaymentId,
        long? amountInCents = null,
        string? reason = null,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Provider-agnostic result from creating a payment.
/// </summary>
public sealed record PaymentProviderResult
{
    /// <summary>
    /// Provider's payment/intent ID (e.g., Stripe PaymentIntent ID).
    /// </summary>
    public required string ProviderPaymentId { get; init; }

    /// <summary>
    /// Client secret for frontend to complete payment (Stripe) or approval URL (PayPal).
    /// </summary>
    public required string ClientSecret { get; init; }

    /// <summary>
    /// Payment status from provider.
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Additional provider-specific data.
    /// </summary>
    public Dictionary<string, string>? Metadata { get; init; }
}

/// <summary>
/// Provider-agnostic webhook event.
/// </summary>
public sealed record PaymentWebhookEvent
{
    /// <summary>
    /// Provider's event ID for idempotency.
    /// </summary>
    public required string EventId { get; init; }

    /// <summary>
    /// Event type (e.g., "payment_intent.succeeded").
    /// </summary>
    public required string EventType { get; init; }

    /// <summary>
    /// Provider's payment ID.
    /// </summary>
    public required string ProviderPaymentId { get; init; }

    /// <summary>
    /// Payment status from event.
    /// </summary>
    public required PaymentWebhookStatus Status { get; init; }

    /// <summary>
    /// Amount in cents (for verification).
    /// </summary>
    public long? AmountInCents { get; init; }

    /// <summary>
    /// Currency code (for verification).
    /// </summary>
    public string? Currency { get; init; }

    /// <summary>
    /// Error message if payment failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Provider error code if payment failed.
    /// </summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// Additional event data.
    /// </summary>
    public Dictionary<string, string>? Metadata { get; init; }
}

/// <summary>
/// Normalized webhook status across providers.
/// </summary>
public enum PaymentWebhookStatus
{
    Processing,
    Succeeded,
    Failed,
    Cancelled,
    Refunded,
    Unknown
}

/// <summary>
/// Provider-agnostic result from refunding a payment.
/// </summary>
public sealed record PaymentRefundResult
{
    /// <summary>
    /// Provider's refund ID (e.g., Stripe Refund ID).
    /// </summary>
    public required string ProviderRefundId { get; init; }

    /// <summary>
    /// Refund status from provider.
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
    /// Additional provider-specific data.
    /// </summary>
    public Dictionary<string, string>? Metadata { get; init; }
}
