namespace OrderService.Infrastructure.EventStore;

/// <summary>
/// Event store entity representing a single domain event in PostgreSQL.
/// Maps to order_events table.
/// </summary>
public sealed class OrderEventEntity
{
    /// <summary>
    /// Primary key (auto-incrementing sequence).
    /// </summary>
    public long EventId { get; set; }

    /// <summary>
    /// Order aggregate ID (partition key for event retrieval).
    /// </summary>
    public Guid AggregateId { get; set; }

    /// <summary>
    /// Fully qualified event type name (e.g., "OrderService.Domain.Events.OrderCreatedEvent").
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// Event payload serialized as JSON (PostgreSQL JSONB column).
    /// </summary>
    public string EventData { get; set; } = string.Empty;

    /// <summary>
    /// Event version within the aggregate (optimistic concurrency control).
    /// Unique constraint: (AggregateId, Version).
    /// </summary>
    public int Version { get; set; }

    /// <summary>
    /// Timestamp when event was persisted (append-only log).
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
