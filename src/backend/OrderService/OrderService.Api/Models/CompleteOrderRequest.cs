namespace OrderService.Api.Models;

/// <summary>
/// API request model for completing an order with delivery file details.
/// </summary>
public sealed class CompleteOrderRequest
{
    /// <summary>
    /// Delivery file ID from FileStorageService.
    /// </summary>
    public Guid DeliveryFileId { get; set; }

    /// <summary>
    /// Download URL for the delivery file.
    /// </summary>
    public string DeliveryFileUrl { get; set; } = string.Empty;

    /// <summary>
    /// Expiration date/time for the delivery file access.
    /// </summary>
    public DateTime DeliveryFileExpiresAt { get; set; }
}
