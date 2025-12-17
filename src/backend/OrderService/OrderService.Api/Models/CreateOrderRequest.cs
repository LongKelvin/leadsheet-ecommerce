namespace OrderService.Api.Models;

/// <summary>
/// API request model for creating an order.
/// </summary>
public sealed class CreateOrderRequest
{
    /// <summary>
    /// Lead sheet ID to order.
    /// </summary>
    public Guid LeadSheetId { get; set; }

    /// <summary>
    /// Price of the order in cents.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Currency code (e.g., "USD").
    /// </summary>
    public string Currency { get; set; } = "USD";

    /// <summary>
    /// User email for delivery.
    /// </summary>
    public string UserEmail { get; set; } = string.Empty;

    /// <summary>
    /// User full name for delivery.
    /// </summary>
    public string UserFullName { get; set; } = string.Empty;

    /// <summary>
    /// Whether this is an anonymous (guest) user order.
    /// </summary>
    public bool IsAnonymousUser { get; set; }
}
