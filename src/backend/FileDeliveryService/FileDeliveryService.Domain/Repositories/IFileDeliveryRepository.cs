using FileDeliveryService.Domain.Entities;

namespace FileDeliveryService.Domain.Repositories;

/// <summary>
/// Repository for file delivery records.
/// </summary>
public interface IFileDeliveryRepository
{
    Task<FileDelivery?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<FileDelivery?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<FileDelivery?> GetByOrderIdAndTokenAsync(Guid orderId, string token, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FileDelivery>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FileDelivery>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task AddAsync(FileDelivery delivery, CancellationToken cancellationToken = default);
    Task UpdateAsync(FileDelivery delivery, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
