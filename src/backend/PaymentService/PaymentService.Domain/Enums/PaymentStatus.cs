namespace PaymentService.Domain.Enums;

/// <summary>
/// Represents the status of a payment throughout its lifecycle.
/// Status transitions are explicit and validated in the Payment entity.
/// </summary>
public enum PaymentStatus
{
    /// <summary>
    /// Payment intent has been created, awaiting payment processing.
    /// </summary>
    Created = 0,

    /// <summary>
    /// Payment is currently being processed by the provider.
    /// </summary>
    Processing = 1,

    /// <summary>
    /// Payment has been successfully completed and confirmed via webhook.
    /// </summary>
    Succeeded = 2,

    /// <summary>
    /// Payment has failed or was declined.
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Payment was cancelled by user or system.
    /// </summary>
    Cancelled = 4,

    /// <summary>
    /// Payment was successfully refunded to the customer.
    /// Terminal state - no further transitions allowed.
    /// </summary>
    Refunded = 5
}
