namespace NotificationService.Application.IntegrationEvents;

/// <summary>
/// Integration event consumed when file delivery is prepared.
/// Published by FileDeliveryService.
/// </summary>
public sealed class FileDeliveryPreparedIntegrationEvent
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
public sealed class DeliveryItem
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Token { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
}
