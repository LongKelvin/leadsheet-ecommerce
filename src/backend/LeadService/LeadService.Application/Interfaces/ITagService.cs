using LeadService.Domain.Entities;

namespace LeadService.Application.Interfaces;

/// <summary>
/// Service interface for Tag management operations
/// Provides CRUD operations and business logic for leadsheet tags
/// </summary>
public interface ITagService
{
    Task<Tag?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Tag?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IEnumerable<Tag>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<IEnumerable<Tag>> GetPopularTagsAsync(int minUsageCount = 10, CancellationToken cancellationToken = default);
    Task<IEnumerable<Tag>> GetUnusedTagsAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Tag>> SearchByNameAsync(string searchTerm, CancellationToken cancellationToken = default);
    Task<Tag> CreateAsync(string name, string? description = null, CancellationToken cancellationToken = default);
    Task<Tag> UpdateAsync(Guid id, string name, string? description = null, CancellationToken cancellationToken = default);
    Task IncrementUsageAsync(Guid id, CancellationToken cancellationToken = default);
    Task DecrementUsageAsync(Guid id, CancellationToken cancellationToken = default);
    Task ActivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default);
}