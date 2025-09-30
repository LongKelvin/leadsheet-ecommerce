using LeadService.Application.Interfaces;
using LeadService.Domain.Entities;
using LeadService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LeadService.Infrastructure.Services;

/// <summary>
/// Service implementation for Tag management operations
/// </summary>
public class TagService : ITagService
{
    private readonly LeadServiceDbContext _context;
    private readonly ILogger<TagService> _logger;

    public TagService(LeadServiceDbContext context, ILogger<TagService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Tag?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Tags
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<Tag?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _context.Tags
            .FirstOrDefaultAsync(t => t.Name == name, cancellationToken);
    }

    public async Task<IEnumerable<Tag>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.Tags.AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(t => t.IsActive);
        }

        return await query
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Tag>> GetPopularTagsAsync(int minUsageCount = 10, CancellationToken cancellationToken = default)
    {
        return await _context.Tags
            .Where(t => t.UsageCount >= minUsageCount && t.IsActive)
            .OrderByDescending(t => t.UsageCount)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Tag>> GetUnusedTagsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Tags
            .Where(t => t.UsageCount == 0)
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Tag>> SearchByNameAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        return await _context.Tags
            .Where(t => t.Name.Contains(searchTerm) && t.IsActive)
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Tag> CreateAsync(string name, string? description = null, CancellationToken cancellationToken = default)
    {
        var tag = Tag.Create(name, description);

        _context.Tags.Add(tag);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created tag {TagName} with ID {TagId}", name, tag.Id);
        return tag;
    }

    public async Task<Tag> UpdateAsync(Guid id, string name, string? description = null, CancellationToken cancellationToken = default)
    {
        var tag = await GetByIdAsync(id, cancellationToken);
        if (tag == null)
        {
            throw new InvalidOperationException($"Tag with ID {id} not found");
        }

        tag.Update(name, description);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated tag {TagName} with ID {TagId}", name, tag.Id);
        return tag;
    }

    public async Task IncrementUsageAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tag = await GetByIdAsync(id, cancellationToken);
        if (tag == null)
        {
            throw new InvalidOperationException($"Tag with ID {id} not found");
        }

        tag.IncrementUsage();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogDebug("Incremented usage for tag {TagName} to {UsageCount}", tag.Name, tag.UsageCount);
    }

    public async Task DecrementUsageAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tag = await GetByIdAsync(id, cancellationToken);
        if (tag == null)
        {
            throw new InvalidOperationException($"Tag with ID {id} not found");
        }

        tag.DecrementUsage();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogDebug("Decremented usage for tag {TagName} to {UsageCount}", tag.Name, tag.UsageCount);
    }

    public async Task ActivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tag = await GetByIdAsync(id, cancellationToken);
        if (tag == null)
        {
            throw new InvalidOperationException($"Tag with ID {id} not found");
        }

        tag.Activate();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Activated tag {TagName} with ID {TagId}", tag.Name, tag.Id);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tag = await GetByIdAsync(id, cancellationToken);
        if (tag == null)
        {
            throw new InvalidOperationException($"Tag with ID {id} not found");
        }

        tag.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deactivated tag {TagName} with ID {TagId}", tag.Name, tag.Id);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tag = await GetByIdAsync(id, cancellationToken);
        if (tag == null)
        {
            return false;
        }

        // Check if tag is used by any lead sheets
        var isUsed = await _context.LeadSheetTags.AnyAsync(lst => lst.TagId == id, cancellationToken);
        if (isUsed)
        {
            _logger.LogWarning("Cannot delete tag {TagName} with ID {TagId} - it is used by lead sheets", tag.Name, id);
            return false;
        }

        _context.Tags.Remove(tag);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted tag {TagName} with ID {TagId}", tag.Name, tag.Id);
        return true;
    }

    public async Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _context.Tags.AnyAsync(t => t.Name == name, cancellationToken);
    }
}