using LeadService.Domain.Entities;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

#pragma warning disable CS8602 // Dereference of a possibly null reference - EF Core navigation properties are loaded via Include
namespace LeadService.Infrastructure.Persistence.Repositories;

public class LeadSheetRepository : ILeadSheetRepository
{
    private readonly LeadServiceDbContext _context;

    public LeadSheetRepository(LeadServiceDbContext context)
    {
        _context = context;
    }

    public async Task<LeadSheet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets
            .Include(x => x.People).ThenInclude(p => p.Person)
            .Include(x => x.Genres).ThenInclude(g => g.Genre)  
            .Include(x => x.Tags).ThenInclude(t => t.Tag)
            .Include(x => x.Files)
            .Include(x => x.MusicalKey)
            .Include(x => x.Pricing).ThenInclude(p => p.Currency)
            .Include(x => x.Statistics)
            .Include(x => x.Copyright)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<LeadSheet>> GetByCreatedByAsync(Guid createdBy, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets
            .Include(x => x.People).ThenInclude(p => p.Person)
            .Include(x => x.Genres).ThenInclude(g => g.Genre)
            .Include(x => x.Tags).ThenInclude(t => t.Tag)
            .Include(x => x.Files)
            .Include(x => x.MusicalKey)
            .Include(x => x.Pricing)
            .Include(x => x.Statistics)
            .Include(x => x.Copyright)
            .Where(x => x.CreatedBy == createdBy)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheet>> GetPublishedAsync(int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets
            .Include(x => x.People).ThenInclude(p => p.Person)
            .Include(x => x.Genres).ThenInclude(g => g.Genre)
            .Include(x => x.Tags).ThenInclude(t => t.Tag)
            .Include(x => x.Files)
            .Include(x => x.MusicalKey)
            .Include(x => x.Pricing).ThenInclude(p => p.Currency)
            .Include(x => x.Statistics)
            .Include(x => x.Copyright)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheet>> SearchAsync(string? searchTerm, int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var query = _context.LeadSheets
            .Include(x => x.People).ThenInclude(p => p.Person)
            .Include(x => x.Genres).ThenInclude(g => g.Genre)
            .Include(x => x.Tags).ThenInclude(t => t.Tag)
            .Include(x => x.Files)
            .Include(x => x.MusicalKey)
            .Include(x => x.Pricing).ThenInclude(p => p.Currency)
            .Include(x => x.Statistics)
            .Include(x => x.Copyright)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var lowerSearchTerm = searchTerm.ToLower();
            query = query.Where(x => 
                x.Title.ToLower().Contains(lowerSearchTerm) ||
                x.People.Any(p => p.Person.Name.ToLower().Contains(lowerSearchTerm)) ||
                (x.Description != null && x.Description.ToLower().Contains(lowerSearchTerm)));
        }

        return await query
            .Where(x => x.IsPublished)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<LeadSheet> AddAsync(LeadSheet leadSheet, CancellationToken cancellationToken = default)
    {
        _context.LeadSheets.Add(leadSheet);
        await _context.SaveChangesAsync(cancellationToken);
        return leadSheet;
    }

    public async Task<LeadSheet> UpdateAsync(LeadSheet leadSheet, CancellationToken cancellationToken = default)
    {
        // Simple approach: Just use Update() which handles all entity states properly
        _context.LeadSheets.Update(leadSheet);
        await _context.SaveChangesAsync(cancellationToken);
        return leadSheet;
    }

    public async Task<LeadSheetFile> AddFileAsync(Guid leadSheetId, FileType fileType, Guid fileId, string objectKey, 
        string? originalFileName, long? fileSizeBytes, string? mimeType, CancellationToken cancellationToken = default)
    {
        // Verify the leadsheet exists
        var exists = await _context.LeadSheets.AnyAsync(x => x.Id == leadSheetId, cancellationToken);
        if (!exists)
            throw new InvalidOperationException($"LeadSheet with ID {leadSheetId} not found");

        // Check if a file with this FileId already exists
        var existingFile = await _context.LeadSheetFiles.FirstOrDefaultAsync(f => f.FileId == fileId, cancellationToken);
        if (existingFile != null)
        {
            // File already exists, just mark it as upload completed if not already done
            if (!existingFile.IsConfirmed)
            {
                existingFile.MarkUploadCompleted();
                await _context.SaveChangesAsync(cancellationToken);
            }
            return existingFile;
        }

        // Create the file using the domain factory method
        var file = LeadSheetFile.Create(
            leadSheetId, 
            fileType, 
            fileId, 
            objectKey, 
            originalFileName, 
            fileSizeBytes, 
            mimeType);

        // Mark the file as upload completed since this is called after FileStorageService confirms upload
        file.MarkUploadCompleted();

        _context.LeadSheetFiles.Add(file);
        await _context.SaveChangesAsync(cancellationToken);
        return file;
    }

    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var result = await _context.SaveChangesAsync(cancellationToken);
        return result > 0;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var leadSheet = await GetByIdAsync(id, cancellationToken);
        if (leadSheet == null) return false;

        _context.LeadSheets.Remove(leadSheet);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets.AnyAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets.CountAsync(cancellationToken);
    }

    public async Task<int> CountPublishedAsync(CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets.CountAsync(x => x.IsPublished && x.Status == LeadSheetStatus.Published, cancellationToken);
    }

    // Enhanced pagination methods
    public async Task<IEnumerable<LeadSheet>> GetAllPaginatedAsync(int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets
            .Include(x => x.People).ThenInclude(p => p.Person)
            .Include(x => x.Genres).ThenInclude(g => g.Genre)  
            .Include(x => x.Tags).ThenInclude(t => t.Tag)
            .Include(x => x.Files)
            .Include(x => x.MusicalKey)
            .Include(x => x.Pricing).ThenInclude(p => p.Currency)
            .Include(x => x.Statistics)
            .Include(x => x.Copyright)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheet>> GetByCreatedByPaginatedAsync(Guid createdBy, int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets
            .Include(x => x.People).ThenInclude(p => p.Person)
            .Include(x => x.Genres).ThenInclude(g => g.Genre)  
            .Include(x => x.Tags).ThenInclude(t => t.Tag)
            .Include(x => x.Files)
            .Include(x => x.MusicalKey)
            .Include(x => x.Pricing).ThenInclude(p => p.Currency)
            .Include(x => x.Statistics)
            .Include(x => x.Copyright)
            .Where(x => x.CreatedBy == createdBy)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheet>> GetByStatusAsync(LeadSheetStatus status, int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets
            .Include(x => x.People).ThenInclude(p => p.Person)
            .Include(x => x.Genres).ThenInclude(g => g.Genre)  
            .Include(x => x.Tags).ThenInclude(t => t.Tag)
            .Include(x => x.Files)
            .Include(x => x.MusicalKey)
            .Include(x => x.Pricing).ThenInclude(p => p.Currency)
            .Include(x => x.Statistics)
            .Include(x => x.Copyright)
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByCreatedByAsync(Guid createdBy, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets.CountAsync(x => x.CreatedBy == createdBy, cancellationToken);
    }

    public async Task<int> CountByStatusAsync(LeadSheetStatus status, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheets.CountAsync(x => x.Status == status, cancellationToken);
    }
}