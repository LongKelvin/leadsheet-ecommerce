using OrderService.Domain.Aggregates;

namespace OrderService.Domain.Repositories;

/// <summary>
/// Repository interface for Order aggregate using event sourcing pattern.
/// </summary>
public interface IOrderRepository
{
    /// <summary>
    /// Load order aggregate from event store by rehydrating from historical events.
    /// </summary>
    /// <param name="orderId">The order aggregate ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Rehydrated order aggregate.</returns>
    /// <exception cref="Exceptions.OrderNotFoundException">Thrown when no events found for order ID.</exception>
    Task<Order> LoadAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Save new events from order aggregate to event store.
    /// Implements optimistic concurrency using version number.
    /// </summary>
    /// <param name="order">Order aggregate with uncommitted events.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="InvalidOperationException">Thrown on concurrency conflict (version mismatch).</exception>
    Task SaveAsync(Order order, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if order exists (has events in event store).
    /// </summary>
    /// <param name="orderId">The order aggregate ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if order exists, false otherwise.</returns>
    Task<bool> ExistsAsync(Guid orderId, CancellationToken cancellationToken = default);
}
