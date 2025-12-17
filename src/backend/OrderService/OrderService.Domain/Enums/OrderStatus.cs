namespace OrderService.Domain.Enums;

/// <summary>
/// Represents the current state of an order in its lifecycle.
/// </summary>
public enum OrderStatus
{
    /// <summary>
    /// Order created, awaiting payment confirmation.
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Payment successful, delivery files created, email sent.
    /// </summary>
    Completed = 1,

    /// <summary>
    /// Payment failed or order processing error occurred.
    /// </summary>
    Failed = 2
}
