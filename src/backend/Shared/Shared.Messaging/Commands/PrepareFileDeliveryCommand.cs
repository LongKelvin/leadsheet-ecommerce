namespace Shared.Messaging.Commands;

/// <summary>
/// Command to prepare file delivery for an order.
/// Sent by OrderService.
/// Consumed by FileDeliveryService.
/// </summary>
public record PrepareFileDeliveryCommand
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public List<FileDeliveryItem> Items { get; init; } = new();
}

public record FileDeliveryItem
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; } = string.Empty;
}
