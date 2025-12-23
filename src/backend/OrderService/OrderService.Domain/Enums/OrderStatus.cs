namespace OrderService.Domain.Enums;

/// <summary>
/// Represents the current state of an order in its lifecycle.
/// </summary>
public enum OrderStatus
{
    /// <summary>
    /// DEPRECATED: Use PendingPayment instead. Kept for backward compatibility.
    /// </summary>
    [Obsolete("Use PendingPayment instead")]
    Pending = 0,

    /// <summary>
    /// Order created, awaiting payment confirmation from Payment Service.
    /// </summary>
    PendingPayment = 1,

    /// <summary>
    /// Payment succeeded, awaiting delivery file creation.
    /// </summary>
    Paid = 2,

    /// <summary>
    /// Payment successful, delivery files created, email sent.
    /// </summary>
    Completed = 3,

    /// <summary>
    /// Payment failed or order processing error occurred.
    /// Terminal state.
    /// </summary>
    Failed = 4,

    /// <summary>
    /// Payment refunded by admin. Delivery files should be invalidated.
    /// Terminal state.
    /// </summary>
    Refunded = 5
}
