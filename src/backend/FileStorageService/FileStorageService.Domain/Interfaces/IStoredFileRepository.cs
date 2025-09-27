using FileStorageService.Domain.Entities;
using FileStorageService.Domain.ValueObjects;

namespace FileStorageService.Domain.Interfaces;

/// <summary>
/// Repository interface for StoredFile aggregate root.
/// </summary>
public interface IStoredFileRepository
{
    Task<StoredFile?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<StoredFile?> FindByObjectKeyAsync(ObjectKey objectKey, CancellationToken cancellationToken = default);
    Task<IEnumerable<StoredFile>> FindByEntityAndPurposeAsync(EntityReference entityRef, FilePurpose purpose, CancellationToken cancellationToken = default);
    Task<IEnumerable<StoredFile>> FindExpiredFilesAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<StoredFile>> FindByEntityAsync(EntityReference entityRef, CancellationToken cancellationToken = default);
    Task<IEnumerable<StoredFile>> FindByOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task SaveAsync(StoredFile storedFile, CancellationToken cancellationToken = default);
    Task UpdateAsync(StoredFile storedFile, CancellationToken cancellationToken = default);
    Task DeleteAsync(StoredFile storedFile, CancellationToken cancellationToken = default);
    Task<int> CountByEntityAsync(EntityReference entityRef, CancellationToken cancellationToken = default);
}
