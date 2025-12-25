namespace OrderService.Application.IntegrationEvents;

/// <summary>
/// Integration event published when an order is created (for analytics/audit).
/// </summary>
public sealed class OrderCreatedIntegrationEvent
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; } // Now non-nullable - guest users created for anonymous purchases
    public Guid LeadSheetId { get; init; }
    public decimal Price { get; init; }
    public string Currency { get; init; } = string.Empty;
    public bool IsAnonymousUser { get; init; }
    public DateTime CreatedAt { get; init; }
}
