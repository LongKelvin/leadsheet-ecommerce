using OrderService.Domain.Enums;
using OrderService.Infrastructure.ReadModels;

namespace OrderService.Infrastructure.Repositories;

/// <summary>
/// Repository interface for OrderReadModel queries.
/// </summary>
public interface IOrderReadModelRepository
{
    /// <summary>
    /// Get order read model by ID.
    /// </summary>
    Task<OrderReadModel?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all orders for a specific user with pagination.
    /// </summary>
    Task<(List<OrderReadModel> Orders, int TotalCount)> GetByUserIdAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get orders by status with pagination.
    /// </summary>
    Task<(List<OrderReadModel> Orders, int TotalCount)> GetByStatusAsync(
        OrderStatus status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get completed orders where email has not been sent (for background job).
    /// </summary>
    Task<List<OrderReadModel>> GetUnsentEmailOrdersAsync(
        int maxOrders,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Insert or update order read model (upsert).
    /// </summary>
    Task SaveAsync(OrderReadModel readModel, CancellationToken cancellationToken = default);

    /// <summary>
    /// Update email sent status for an order.
    /// </summary>
    Task MarkEmailSentAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Increment email delivery attempt counter.
    /// </summary>
    Task IncrementEmailAttemptsAsync(Guid orderId, CancellationToken cancellationToken = default);
}
