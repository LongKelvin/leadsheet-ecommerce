using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using OrderService.Domain.Aggregates;
using OrderService.Domain.Events;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Repositories;
using OrderService.Infrastructure.Data;
using OrderService.Infrastructure.EventStore;

namespace OrderService.Infrastructure.Repositories;

/// <summary>
/// Event store repository implementation using PostgreSQL.
/// Implements optimistic concurrency via version column.
/// </summary>
public sealed class EventStoreRepository : IOrderRepository
{
    private readonly OrderDbContext _context;
    private readonly ILogger<EventStoreRepository> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public EventStoreRepository(OrderDbContext context, ILogger<EventStoreRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Load order aggregate by rehydrating from event stream.
    /// </summary>
    public async Task<Order> LoadAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var eventEntities = await _context.OrderEvents
            .Where(e => e.AggregateId == orderId)
            .OrderBy(e => e.Version)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (eventEntities.Count == 0)
        {
            throw new OrderNotFoundException(orderId);
        }

        var events = eventEntities.Select(DeserializeEvent).ToList();

        var order = Order.LoadFromHistory(events);

        _logger.LogDebug("Loaded order {OrderId} with {EventCount} events (version {Version})",
            orderId, eventEntities.Count, order.Version);

        return order;
    }

    /// <summary>
    /// Save uncommitted events from aggregate to event store.
    /// Implements optimistic concurrency - throws on version conflict.
    /// </summary>
    public async Task SaveAsync(Order order, CancellationToken cancellationToken = default)
    {
        var uncommittedEvents = order.UncommittedEvents.ToList();
        if (uncommittedEvents.Count == 0)
        {
            _logger.LogDebug("No uncommitted events to save for order {OrderId}", order.Id);
            return;
        }

        // Calculate expected version (current version - uncommitted event count)
        var expectedVersion = order.Version - uncommittedEvents.Count;

        // Verify no concurrent modifications (optimistic concurrency check)
        // For new aggregates, expectedVersion will be -1 (0 - 1 = -1)
        // We need to check if any events exist to distinguish between:
        // - New aggregate (no events exist, should return null)
        // - Existing aggregate (events exist, return max version)
        var existingEventVersion = await _context.OrderEvents
            .Where(e => e.AggregateId == order.Id)
            .OrderByDescending(e => e.Version)
            .Select(e => (int?)e.Version)  // Cast to nullable int
            .FirstOrDefaultAsync(cancellationToken);

        // Convert null to -1 for new aggregates (no events exist yet)
        var currentVersion = existingEventVersion ?? -1;

        if (currentVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict detected for order {order.Id}. " +
                $"Expected version {expectedVersion}, but found {currentVersion}.");
        }

        // Serialize and persist events
        var eventEntities = uncommittedEvents
            .Select((evt, index) => SerializeEvent(evt, order.Id, expectedVersion + index + 1))
            .ToList();

        await _context.OrderEvents.AddRangeAsync(eventEntities, cancellationToken);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);

            order.ClearUncommittedEvents();

            _logger.LogInformation("Saved {EventCount} events for order {OrderId} (version {Version})",
                uncommittedEvents.Count, order.Id, order.Version);
        }
        catch (DbUpdateException ex)
        {
            // Unique constraint violation on (AggregateId, Version)
            _logger.LogError(ex, "Failed to save events for order {OrderId} - concurrency conflict", order.Id);
            throw new InvalidOperationException(
                $"Concurrency conflict detected while saving order {order.Id}. Another process modified the order.", ex);
        }
    }

    /// <summary>
    /// Check if order exists in event store.
    /// </summary>
    public async Task<bool> ExistsAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await _context.OrderEvents
            .AnyAsync(e => e.AggregateId == orderId, cancellationToken);
    }

    /// <summary>
    /// Serialize domain event to event store entity.
    /// </summary>
    private static OrderEventEntity SerializeEvent(IDomainEvent @event, Guid aggregateId, int version)
    {
        var eventData = JsonSerializer.Serialize(@event, @event.GetType(), JsonOptions);

        return new OrderEventEntity
        {
            AggregateId = aggregateId,
            EventType = @event.GetType().AssemblyQualifiedName ?? @event.GetType().FullName!,
            EventData = eventData,
            Version = version,
            CreatedAt = @event.OccurredAt
        };
    }

    /// <summary>
    /// Deserialize event store entity to domain event.
    /// </summary>
    private static IDomainEvent DeserializeEvent(OrderEventEntity entity)
    {
        var eventType = Type.GetType(entity.EventType)
            ?? throw new InvalidOperationException($"Cannot resolve event type: {entity.EventType}");

        var @event = JsonSerializer.Deserialize(entity.EventData, eventType, JsonOptions) as IDomainEvent
            ?? throw new InvalidOperationException($"Failed to deserialize event: {entity.EventType}");

        return @event;
    }
}
