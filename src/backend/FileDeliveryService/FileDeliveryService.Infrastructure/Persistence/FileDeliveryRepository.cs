using FileDeliveryService.Domain.Entities;
using FileDeliveryService.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FileDeliveryService.Infrastructure.Persistence;

/// <summary>
/// Repository implementation for file delivery records.
/// </summary>
public sealed class FileDeliveryRepository : IFileDeliveryRepository
{
    private readonly FileDeliveryDbContext _context;

    public FileDeliveryRepository(FileDeliveryDbContext context)
    {
        _context = context;
    }

    public async Task<FileDelivery?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.FileDeliveries.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task<FileDelivery?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        return await _context.FileDeliveries
            .FirstOrDefaultAsync(d => d.Token == token, cancellationToken);
    }

    public async Task<FileDelivery?> GetByOrderIdAndTokenAsync(Guid orderId, string token, CancellationToken cancellationToken = default)
    {
        return await _context.FileDeliveries
            .FirstOrDefaultAsync(d => d.OrderId == orderId && d.Token == token, cancellationToken);
    }

    public async Task<IReadOnlyList<FileDelivery>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await _context.FileDeliveries
            .Where(d => d.OrderId == orderId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FileDelivery>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.FileDeliveries
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await _context.FileDeliveries.AnyAsync(d => d.OrderId == orderId, cancellationToken);
    }

    public async Task AddAsync(FileDelivery delivery, CancellationToken cancellationToken = default)
    {
        await _context.FileDeliveries.AddAsync(delivery, cancellationToken);
    }

    public Task UpdateAsync(FileDelivery delivery, CancellationToken cancellationToken = default)
    {
        _context.FileDeliveries.Update(delivery);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
