using LeadService.Application.Interfaces;
using LeadService.Domain.Entities;
using LeadService.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LeadService.Infrastructure.Services;

/// <summary>
/// Service implementation for Genre management operations
/// </summary>
public class GenreService : IGenreService
{
    private readonly LeadServiceDbContext _context;
    private readonly ILogger<GenreService> _logger;

    public GenreService(LeadServiceDbContext context, ILogger<GenreService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Genre?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Genres
            .Include(g => g.ParentGenre)
            .Include(g => g.SubGenres)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
    }

    public async Task<Genre?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _context.Genres
            .Include(g => g.ParentGenre)
            .Include(g => g.SubGenres)
            .FirstOrDefaultAsync(g => g.Name == name, cancellationToken);
    }

    public async Task<IEnumerable<Genre>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.Genres
            .Include(g => g.ParentGenre)
            .Include(g => g.SubGenres)
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(g => g.IsActive);
        }

        return await query
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Genre>> GetTopLevelGenresAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Genres
            .Include(g => g.SubGenres)
            .Where(g => g.ParentGenreId == null && g.IsActive)
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Genre>> GetSubGenresAsync(Guid parentGenreId, CancellationToken cancellationToken = default)
    {
        return await _context.Genres
            .Include(g => g.ParentGenre)
            .Where(g => g.ParentGenreId == parentGenreId && g.IsActive)
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Genre> CreateAsync(string name, string? description = null, Guid? parentGenreId = null, int displayOrder = 0, CancellationToken cancellationToken = default)
    {
        var genre = Genre.Create(name, description, parentGenreId, displayOrder);

        _context.Genres.Add(genre);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created genre {GenreName} with ID {GenreId}", name, genre.Id);
        return genre;
    }

    public async Task<Genre> UpdateAsync(Guid id, string name, string? description = null, int displayOrder = 0, CancellationToken cancellationToken = default)
    {
        var genre = await GetByIdAsync(id, cancellationToken);
        if (genre == null)
        {
            throw new InvalidOperationException($"Genre with ID {id} not found");
        }

        genre.Update(name, description, displayOrder);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated genre {GenreName} with ID {GenreId}", name, genre.Id);
        return genre;
    }

    public async Task ActivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var genre = await GetByIdAsync(id, cancellationToken);
        if (genre == null)
        {
            throw new InvalidOperationException($"Genre with ID {id} not found");
        }

        genre.Activate();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Activated genre {GenreName} with ID {GenreId}", genre.Name, genre.Id);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var genre = await GetByIdAsync(id, cancellationToken);
        if (genre == null)
        {
            throw new InvalidOperationException($"Genre with ID {id} not found");
        }

        genre.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deactivated genre {GenreName} with ID {GenreId}", genre.Name, genre.Id);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var genre = await GetByIdAsync(id, cancellationToken);
        if (genre == null)
        {
            return false;
        }

        // Check if genre is used by any lead sheets
        var isUsed = await _context.LeadSheetGenres.AnyAsync(lg => lg.GenreId == id, cancellationToken);
        if (isUsed)
        {
            _logger.LogWarning("Cannot delete genre {GenreName} with ID {GenreId} - it is used by lead sheets", genre.Name, id);
            return false;
        }

        // Check if genre has sub-genres
        if (genre.HasSubGenres)
        {
            _logger.LogWarning("Cannot delete genre {GenreName} with ID {GenreId} - it has sub-genres", genre.Name, id);
            return false;
        }

        _context.Genres.Remove(genre);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted genre {GenreName} with ID {GenreId}", genre.Name, genre.Id);
        return true;
    }

    public async Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _context.Genres.AnyAsync(g => g.Name == name, cancellationToken);
    }

    public Task<bool> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<bool> IsGenreInUseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}