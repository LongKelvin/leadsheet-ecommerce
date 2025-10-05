using LeadService.Domain.Entities;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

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
            .Include(x => x.Pricing)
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
            .Include(x => x.Pricing)
            .Include(x => x.Statistics)
            .Include(x => x.Copyright)
            .Where(x => x.IsPublished)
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
            .Include(x => x.Pricing)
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
        // Check if the entity is already being tracked by EF
        var trackedEntity = _context.Entry(leadSheet);
        
        if (trackedEntity.State == EntityState.Detached)
        {
            // Entity is not tracked, use Update() to mark all properties as modified
            _context.LeadSheets.Update(leadSheet);
        }
        else
        {
            // Entity is already tracked, EF will automatically detect changes
            // No need to call Update() as it would cause concurrency issues
            trackedEntity.State = EntityState.Modified;
        }
        
        await _context.SaveChangesAsync(cancellationToken);
        return leadSheet;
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
        return await _context.LeadSheets.CountAsync(x => x.IsPublished, cancellationToken);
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
            .Include(x => x.Pricing)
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
            .Include(x => x.Pricing)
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
            .Include(x => x.Pricing)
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