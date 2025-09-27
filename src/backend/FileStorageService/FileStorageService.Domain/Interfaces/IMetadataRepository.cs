// Ignore Spelling: Metadata

using FileStorageService.Domain.Entities;

namespace FileStorageService.Domain.Interfaces;

/// <summary>
/// Abstraction for file metadata persistence (PostgreSQL).
/// </summary>
public interface IMetadataRepository
{
    Task SaveAsync(FileMetadata metadata, CancellationToken cancellationToken = default);
    Task<FileMetadata?> GetByIdAsync(Guid fileId, CancellationToken cancellationToken = default);
    Task UpdateAsync(FileMetadata metadata, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid fileId, CancellationToken cancellationToken = default);
    Task<List<FileMetadata>> GetFilesForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
