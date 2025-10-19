using LeadService.Domain.Entities;

namespace LeadService.Application.Interfaces;

/// <summary>
/// Service interface for Genre management operations
/// Provides CRUD operations and business logic for music genres
/// </summary>
public interface IGenreService
{
    Task<Genre?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Genre?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IEnumerable<Genre>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<IEnumerable<Genre>> GetTopLevelGenresAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Genre>> GetSubGenresAsync(Guid parentGenreId, CancellationToken cancellationToken = default);
    Task<Genre> CreateAsync(string name, string? description = null, Guid? parentGenreId = null, int displayOrder = 0, CancellationToken cancellationToken = default);
    Task<Genre> UpdateAsync(Guid id, string name, string? description = null, int displayOrder = 0, CancellationToken cancellationToken = default);
    Task ActivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default);
    
    // Additional methods for MediatR CRUD operations
    Task<bool> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> IsGenreInUseAsync(Guid id, CancellationToken cancellationToken = default);
}