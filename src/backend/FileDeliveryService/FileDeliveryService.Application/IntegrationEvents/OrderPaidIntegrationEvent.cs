namespace FileDeliveryService.Application.IntegrationEvents;

/// <summary>
/// Integration event consumed when an order is paid.
/// Published by OrderService.
/// </summary>
public sealed class OrderPaidIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public string BuyerEmail { get; init; } = string.Empty;
    public string? BuyerName { get; init; }
    public List<OrderPaidItem> Items { get; init; } = new();
}

/// <summary>
/// Individual item in a paid order.
/// </summary>
public sealed class OrderPaidItem
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; } = string.Empty;
    public decimal Price { get; init; }
}
