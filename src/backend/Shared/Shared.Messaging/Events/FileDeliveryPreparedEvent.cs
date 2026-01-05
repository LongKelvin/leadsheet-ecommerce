namespace Shared.Messaging.Events;

/// <summary>
/// Integration event published when file delivery is prepared.
/// Published by FileDeliveryService.
/// Consumed by NotificationService.
/// </summary>
public record FileDeliveryPreparedEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public Guid OrderId { get; init; }
    public string BuyerEmail { get; init; } = string.Empty;
    public string? BuyerName { get; init; }
    public List<DeliveryItem> DeliveryItems { get; init; } = new();
}

/// <summary>
/// Individual delivery item with download information.
/// </summary>
public record DeliveryItem
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Token { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
}
