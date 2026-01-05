namespace Shared.Messaging.Events;

/// <summary>
/// Event published when an order has been successfully created.
/// Published by OrderService.
/// Consumed by PaymentService, FileDeliveryService.
/// </summary>
public record OrderCreatedEvent
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = "USD";
    public DateTime CreatedAt { get; init; }
    public List<OrderLineItem> LineItems { get; init; } = new();
}

/// <summary>
/// Event published when an order payment has been confirmed.
/// Published by OrderService.
/// Consumed by FileDeliveryService.
/// </summary>
public record OrderPaidEvent
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public string BuyerEmail { get; init; } = string.Empty;
    public string? BuyerName { get; init; }
    public decimal Amount { get; init; }
    public DateTime PaidAt { get; init; }
    public List<OrderLineItem> LineItems { get; init; } = new();
}

/// <summary>
/// Event published when an order has been cancelled.
/// Published by OrderService.
/// Consumed by PaymentService, FileDeliveryService.
/// </summary>
public record OrderCancelledEvent
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
    public DateTime CancelledAt { get; init; }
}

/// <summary>
/// Represents an individual item in an order.
/// </summary>
public record OrderLineItem
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int Quantity { get; init; }
}
