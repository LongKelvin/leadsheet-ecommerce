using OrderService.Application.Models;

namespace OrderService.Application.Repositories;

/// <summary>
/// Repository interface for querying order read models (Application layer abstraction).
/// </summary>
public interface IOrderReadModelRepository
{
    Task<OrderReadModel?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<OrderReadModel> Orders, int TotalCount)> GetByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<OrderReadModel> Orders, int TotalCount)> GetByStatusAsync(string status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderReadModel>> GetUnsentEmailOrdersAsync(int maxOrders = 100, CancellationToken cancellationToken = default);
    Task SaveAsync(OrderReadModel readModel, CancellationToken cancellationToken = default);
    Task MarkEmailSentAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task IncrementEmailAttemptsAsync(Guid orderId, CancellationToken cancellationToken = default);
}
