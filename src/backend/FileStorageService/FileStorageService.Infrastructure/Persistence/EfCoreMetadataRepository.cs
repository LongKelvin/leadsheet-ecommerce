// Ignore Spelling: Ef Metadata

using FileStorageService.Domain.Entities;
using FileStorageService.Domain.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace FileStorageService.Infrastructure.Persistence;

public class EfCoreMetadataRepository(FileStorageDbContext context) : IMetadataRepository
{
    private readonly FileStorageDbContext _context = context;

    public async Task SaveAsync(FileMetadata metadata, CancellationToken cancellationToken = default)
    {
        await _context.Files.AddAsync(metadata, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<FileMetadata?> GetByIdAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        return await _context.Files.FindAsync([fileId], cancellationToken);
    }

    public async Task UpdateAsync(FileMetadata metadata, CancellationToken cancellationToken = default)
    {
        _context.Files.Update(metadata);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Files.FindAsync([fileId], cancellationToken);
        if (entity != null)
        {
            _context.Files.Remove(entity);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<List<FileMetadata>> GetFilesForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Files.Where(f => f.OwnerId == userId).ToListAsync(cancellationToken);
    }
}