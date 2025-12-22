using PaymentService.Domain.Enums;
using PaymentService.Domain.Events;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Domain.Entities;

/// <summary>
/// Payment aggregate root representing a payment transaction.
/// Follows DDD principles with rich domain logic and explicit state transitions.
/// One payment per order - payment status is the source of truth.
/// </summary>
public sealed class Payment
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid UserId { get; private set; }
    public PaymentProvider Provider { get; private set; }
    public string ProviderPaymentId { get; private set; } = string.Empty;
    public Money Amount { get; private set; } = null!;
    public PaymentStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ProcessingAt { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public DateTime? RefundedAt { get; private set; }
    public string? RefundReason { get; private set; }
    public string? ProviderRefundId { get; private set; }
    public string? FailureReason { get; private set; }
    public string? ProviderErrorCode { get; private set; }

    /// <summary>
    /// Provider-specific event ID for idempotency (e.g., Stripe event ID).
    /// Used to prevent duplicate webhook processing.
    /// </summary>
    public string? ProviderEventId { get; private set; }

    /// <summary>
    /// Additional metadata from provider (e.g., payment method details, receipt URL).
    /// </summary>
    public Dictionary<string, string> Metadata { get; private set; } = new();

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private Payment() { }

    /// <summary>
    /// Creates a new payment for a paid order.
    /// Factory method enforces business rule: Payment Service only handles paid orders.
    /// </summary>
    public static Payment Create(
        Guid orderId,
        Guid userId,
        PaymentProvider provider,
        string providerPaymentId,
        Money amount)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("Order ID is required.", nameof(orderId));

        if (userId == Guid.Empty)
            throw new ArgumentException("User ID is required.", nameof(userId));

        if (string.IsNullOrWhiteSpace(providerPaymentId))
            throw new ArgumentException("Provider payment ID is required.", nameof(providerPaymentId));

        if (amount is null)
            throw new ArgumentNullException(nameof(amount));

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            UserId = userId,
            Provider = provider,
            ProviderPaymentId = providerPaymentId,
            Amount = amount,
            Status = PaymentStatus.Created,
            CreatedAt = DateTime.UtcNow,
            Metadata = new Dictionary<string, string>()
        };

        payment.RaiseDomainEvent(new PaymentCreatedEvent
        {
            PaymentId = payment.Id,
            OrderId = payment.OrderId,
            UserId = payment.UserId,
            Provider = payment.Provider,
            Amount = payment.Amount,
            ProviderPaymentId = payment.ProviderPaymentId
        });

        return payment;
    }

    /// <summary>
    /// Marks payment as processing.
    /// Called when payment provider notifies that payment is being processed.
    /// </summary>
    public void MarkAsProcessing()
    {
        if (Status != PaymentStatus.Created)
            throw new InvalidOperationException($"Cannot mark payment as processing from status {Status}.");

        Status = PaymentStatus.Processing;
        ProcessingAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marks payment as succeeded.
    /// ONLY called after webhook verification - this is the trusted source of payment success.
    /// </summary>
    public void MarkAsSucceeded(string? providerEventId = null)
    {
        if (Status == PaymentStatus.Succeeded)
        {
            // Idempotent - already succeeded
            return;
        }

        if (Status != PaymentStatus.Created && Status != PaymentStatus.Processing)
            throw new InvalidOperationException($"Cannot mark payment as succeeded from status {Status}.");

        Status = PaymentStatus.Succeeded;
        PaidAt = DateTime.UtcNow;
        ProviderEventId = providerEventId;

        RaiseDomainEvent(new PaymentSucceededEvent
        {
            PaymentId = Id,
            OrderId = OrderId,
            UserId = UserId,
            Provider = Provider,
            Amount = Amount,
            PaidAt = PaidAt.Value,
            ProviderPaymentId = ProviderPaymentId,
            ProviderEventId = providerEventId
        });
    }

    /// <summary>
    /// Marks payment as failed.
    /// Called after webhook notification or provider error.
    /// </summary>
    public void MarkAsFailed(string reason, string? providerErrorCode = null, string? providerEventId = null)
    {
        if (Status == PaymentStatus.Failed)
        {
            // Idempotent - already failed
            return;
        }

        if (Status == PaymentStatus.Succeeded)
            throw new InvalidOperationException("Cannot mark a succeeded payment as failed.");

        Status = PaymentStatus.Failed;
        FailureReason = reason;
        ProviderErrorCode = providerErrorCode;
        ProviderEventId = providerEventId;

        RaiseDomainEvent(new PaymentFailedEvent
        {
            PaymentId = Id,
            OrderId = OrderId,
            UserId = UserId,
            Provider = Provider,
            Reason = reason,
            ProviderErrorCode = providerErrorCode,
            ProviderEventId = providerEventId
        });
    }

    /// <summary>
    /// Marks payment as cancelled.
    /// Called when user cancels or payment times out.
    /// </summary>
    public void MarkAsCancelled(string reason)
    {
        if (Status == PaymentStatus.Succeeded)
            throw new InvalidOperationException("Cannot cancel a succeeded payment.");

        if (Status == PaymentStatus.Cancelled)
            return; // Idempotent

        Status = PaymentStatus.Cancelled;
        FailureReason = reason;
    }

    /// <summary>
    /// Marks payment as refunded.
    /// ONLY called after Stripe refund webhook verification.
    /// Can only refund successfully paid payments.
    /// </summary>
    public void MarkAsRefunded(string providerRefundId, string? refundReason = null, string? providerEventId = null)
    {
        if (string.IsNullOrWhiteSpace(providerRefundId))
            throw new ArgumentException("Provider refund ID is required.", nameof(providerRefundId));

        if (Status == PaymentStatus.Refunded)
        {
            // Idempotent - already refunded
            return;
        }

        if (Status != PaymentStatus.Succeeded)
            throw new InvalidOperationException($"Cannot refund payment with status {Status}. Only succeeded payments can be refunded.");

        Status = PaymentStatus.Refunded;
        RefundedAt = DateTime.UtcNow;
        ProviderRefundId = providerRefundId;
        RefundReason = refundReason;
        ProviderEventId = providerEventId;

        RaiseDomainEvent(new PaymentRefundedEvent
        {
            PaymentId = Id,
            OrderId = OrderId,
            UserId = UserId,
            Provider = Provider,
            Amount = Amount,
            RefundedAt = RefundedAt.Value,
            ProviderPaymentId = ProviderPaymentId,
            ProviderRefundId = providerRefundId,
            RefundReason = refundReason,
            ProviderEventId = providerEventId
        });
    }

    /// <summary>
    /// Adds or updates metadata.
    /// </summary>
    public void AddMetadata(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Metadata key cannot be empty.", nameof(key));

        Metadata[key] = value ?? string.Empty;
    }

    /// <summary>
    /// Checks if this payment has already been processed by a specific provider event.
    /// Used for webhook idempotency.
    /// </summary>
    public bool IsProcessedByEvent(string providerEventId)
    {
        return !string.IsNullOrWhiteSpace(ProviderEventId) &&
               string.Equals(ProviderEventId, providerEventId, StringComparison.OrdinalIgnoreCase);
    }

    private void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
