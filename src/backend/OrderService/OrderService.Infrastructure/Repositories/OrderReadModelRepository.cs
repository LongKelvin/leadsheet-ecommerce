using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Enums;
using OrderService.Infrastructure.Data;
using OrderService.Infrastructure.ReadModels;

namespace OrderService.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for OrderReadModel queries.
/// </summary>
public sealed class OrderReadModelRepository : IOrderReadModelRepository
{
    private readonly OrderDbContext _context;
    private readonly ILogger<OrderReadModelRepository> _logger;

    public OrderReadModelRepository(OrderDbContext context, ILogger<OrderReadModelRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<OrderReadModel?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await _context.OrderReadModels
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    public async Task<(List<OrderReadModel> Orders, int TotalCount)> GetByUserIdAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.OrderReadModels
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var orders = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return (orders, totalCount);
    }

    public async Task<(List<OrderReadModel> Orders, int TotalCount)> GetByStatusAsync(
        OrderStatus status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.OrderReadModels
            .Where(o => o.Status == status)
            .OrderByDescending(o => o.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var orders = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return (orders, totalCount);
    }

    public async Task<List<OrderReadModel>> GetUnsentEmailOrdersAsync(
        int maxOrders,
        CancellationToken cancellationToken = default)
    {
        return await _context.OrderReadModels
            .Where(o => o.Status == OrderStatus.Completed && !o.EmailSent)
            .OrderBy(o => o.CompletedAt)
            .Take(maxOrders)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task SaveAsync(OrderReadModel readModel, CancellationToken cancellationToken = default)
    {
        var existing = await _context.OrderReadModels
            .FirstOrDefaultAsync(o => o.Id == readModel.Id, cancellationToken);

        if (existing == null)
        {
            await _context.OrderReadModels.AddAsync(readModel, cancellationToken);
            _logger.LogDebug("Inserting new read model for order {OrderId}", readModel.Id);
        }
        else
        {
            // Update existing read model
            _context.Entry(existing).CurrentValues.SetValues(readModel);
            _logger.LogDebug("Updating read model for order {OrderId}", readModel.Id);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkEmailSentAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _context.OrderReadModels.FindAsync(new object[] { orderId }, cancellationToken);
        if (order != null)
        {
            order.EmailSent = true;
            order.EmailSentAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Marked email as sent for order {OrderId}", orderId);
        }
    }

    public async Task IncrementEmailAttemptsAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _context.OrderReadModels.FindAsync(new object[] { orderId }, cancellationToken);
        if (order != null)
        {
            order.EmailDeliveryAttempts++;
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogDebug("Incremented email attempts for order {OrderId} to {Attempts}",
                orderId, order.EmailDeliveryAttempts);
        }
    }
}
