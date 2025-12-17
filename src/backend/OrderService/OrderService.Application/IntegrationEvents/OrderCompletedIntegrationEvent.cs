namespace OrderService.Application.IntegrationEvents;

/// <summary>
/// Integration event published when an order is completed.
/// Triggers email delivery with download URL for the purchased leadsheet.
/// </summary>
public sealed class OrderCompletedIntegrationEvent
{
    public Guid OrderId { get; init; }
    public Guid? UserId { get; init; }
    public Guid LeadSheetId { get; init; }
    public string UserEmail { get; init; } = string.Empty;
    public string UserFullName { get; init; } = string.Empty;
    public string LeadSheetTitle { get; init; } = string.Empty;
    public string LeadSheetComposer { get; init; } = string.Empty;
    public string DeliveryFileUrl { get; init; } = string.Empty;
    public DateTime DeliveryFileExpiresAt { get; init; }
    public DateTime CompletedAt { get; init; }
}
