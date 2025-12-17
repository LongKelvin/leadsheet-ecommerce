using OrderService.Domain.Enums;
using OrderService.Domain.Events;
using OrderService.Domain.Exceptions;

namespace OrderService.Domain.Aggregates;

/// <summary>
/// Order aggregate root implementing event sourcing pattern.
/// All state changes are represented as domain events.
/// </summary>
public sealed class Order
{
    // Current state (rebuilt from events)
    public Guid Id { get; private set; }
    public Guid? UserId { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public decimal Price { get; private set; }
    public string Currency { get; private set; } = "USD";
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? FailureReason { get; private set; }

    // Email delivery details (denormalized for performance)
    public string UserEmail { get; private set; } = string.Empty;
    public string UserFullName { get; private set; } = string.Empty;
    public bool IsAnonymousUser { get; private set; }
    public string LeadSheetTitle { get; private set; } = string.Empty;
    public string? LeadSheetComposer { get; private set; }

    // File delivery details
    public Guid? DeliveryFileId { get; private set; }
    public string? DeliveryFileUrl { get; private set; }
    public DateTime? DeliveryFileExpiresAt { get; private set; }

    // Event sourcing metadata
    private readonly List<IDomainEvent> _uncommittedEvents = new();
    public IReadOnlyCollection<IDomainEvent> UncommittedEvents => _uncommittedEvents.AsReadOnly();
    public int Version { get; private set; }

    // Private constructor for EF Core
    private Order() { }

    /// <summary>
    /// Factory method to create a new order.
    /// Raises OrderCreatedEvent.
    /// </summary>
    public static Order Create(
        Guid orderId,
        Guid? userId,
        Guid leadSheetId,
        decimal price,
        string currency,
        string userEmail,
        string userFullName,
        bool isAnonymousUser,
        string leadSheetTitle,
        string? leadSheetComposer)
    {
        var order = new Order();

        var @event = new OrderCreatedEvent
        {
            OrderId = orderId,
            UserId = userId,
            LeadSheetId = leadSheetId,
            Price = price,
            Currency = currency,
            UserEmail = userEmail,
            UserFullName = userFullName,
            IsAnonymousUser = isAnonymousUser,
            LeadSheetTitle = leadSheetTitle,
            LeadSheetComposer = leadSheetComposer
        };

        order.Apply(@event);
        order._uncommittedEvents.Add(@event);

        return order;
    }

    /// <summary>
    /// Mark order as completed after successful payment.
    /// Raises OrderCompletedEvent.
    /// </summary>
    public void Complete(Guid deliveryFileId, string deliveryFileUrl, DateTime deliveryFileExpiresAt)
    {
        if (Status != OrderStatus.Pending)
        {
            throw new InvalidOrderStateException(
                Id,
                Status.ToString(),
                "Complete",
                $"Cannot complete order {Id} because it is in state {Status}. Only Pending orders can be completed.");
        }

        var @event = new OrderCompletedEvent
        {
            OrderId = Id,
            CompletedAt = DateTime.UtcNow,
            DeliveryFileId = deliveryFileId,
            DeliveryFileUrl = deliveryFileUrl,
            DeliveryFileExpiresAt = deliveryFileExpiresAt
        };

        Apply(@event);
        _uncommittedEvents.Add(@event);
    }

    /// <summary>
    /// Mark order as failed (payment declined, processing error, etc.).
    /// Raises OrderFailedEvent.
    /// </summary>
    public void Fail(string failureReason)
    {
        if (Status != OrderStatus.Pending)
        {
            throw new InvalidOrderStateException(
                Id,
                Status.ToString(),
                "Fail",
                $"Cannot fail order {Id} because it is in state {Status}. Only Pending orders can be failed.");
        }

        var @event = new OrderFailedEvent
        {
            OrderId = Id,
            FailureReason = failureReason,
            FailedAt = DateTime.UtcNow
        };

        Apply(@event);
        _uncommittedEvents.Add(@event);
    }

    /// <summary>
    /// Apply an event to update aggregate state.
    /// Used during command processing (new events) and rehydration (historical events).
    /// </summary>
    private void Apply(IDomainEvent @event)
    {
        switch (@event)
        {
            case OrderCreatedEvent e:
                Apply(e);
                break;
            case OrderCompletedEvent e:
                Apply(e);
                break;
            case OrderFailedEvent e:
                Apply(e);
                break;
            default:
                throw new InvalidOperationException($"Unknown event type: {@event.GetType().Name}");
        }

        Version++;
    }

    /// <summary>
    /// Apply OrderCreatedEvent to set initial state.
    /// </summary>
    private void Apply(OrderCreatedEvent @event)
    {
        Id = @event.OrderId;
        UserId = @event.UserId;
        LeadSheetId = @event.LeadSheetId;
        Price = @event.Price;
        Currency = @event.Currency;
        Status = OrderStatus.Pending;
        CreatedAt = @event.OccurredAt;

        // Email delivery details
        UserEmail = @event.UserEmail;
        UserFullName = @event.UserFullName;
        IsAnonymousUser = @event.IsAnonymousUser;
        LeadSheetTitle = @event.LeadSheetTitle;
        LeadSheetComposer = @event.LeadSheetComposer;
    }

    /// <summary>
    /// Apply OrderCompletedEvent to mark order as completed.
    /// </summary>
    private void Apply(OrderCompletedEvent @event)
    {
        Status = OrderStatus.Completed;
        CompletedAt = @event.CompletedAt;
        DeliveryFileId = @event.DeliveryFileId;
        DeliveryFileUrl = @event.DeliveryFileUrl;
        DeliveryFileExpiresAt = @event.DeliveryFileExpiresAt;
    }

    /// <summary>
    /// Apply OrderFailedEvent to mark order as failed.
    /// </summary>
    private void Apply(OrderFailedEvent @event)
    {
        Status = OrderStatus.Failed;
        FailureReason = @event.FailureReason;
    }

    /// <summary>
    /// Rehydrate aggregate from historical events (event store load).
    /// </summary>
    public static Order LoadFromHistory(IEnumerable<IDomainEvent> events)
    {
        var order = new Order();

        foreach (var @event in events)
        {
            order.Apply(@event);
        }

        return order;
    }

    /// <summary>
    /// Clear uncommitted events after successful persistence.
    /// Called by repository after saving to event store.
    /// </summary>
    public void ClearUncommittedEvents()
    {
        _uncommittedEvents.Clear();
    }
}
