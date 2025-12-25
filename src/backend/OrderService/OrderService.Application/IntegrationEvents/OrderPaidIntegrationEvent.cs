namespace OrderService.Application.IntegrationEvents;

/// <summary>
/// Integration event published when an order is marked as paid.
/// Consumed by FileDeliveryService to prepare secure download tokens.
/// Must be idempotent - downstream services should handle duplicate events gracefully.
/// </summary>
public sealed class OrderPaidIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public string BuyerEmail { get; init; } = string.Empty;
    public string? BuyerName { get; init; }
    public List<OrderPaidItem> Items { get; init; } = new();
}

/// <summary>
/// Individual item in a paid order for delivery processing.
/// </summary>
public sealed class OrderPaidItem
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; } = string.Empty;
    public decimal Price { get; init; }
}
