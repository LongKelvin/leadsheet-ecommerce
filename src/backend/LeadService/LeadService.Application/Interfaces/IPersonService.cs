using LeadService.Domain.Entities;

namespace LeadService.Application.Interfaces;

/// <summary>
/// Service interface for Person management operations
/// Provides CRUD operations and business logic for musicians and composers
/// </summary>
public interface IPersonService
{
    Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Person?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IEnumerable<Person>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<IEnumerable<Person>> SearchByNameAsync(string searchTerm, CancellationToken cancellationToken = default);
    Task<IEnumerable<Person>> GetByNationalityAsync(string nationality, CancellationToken cancellationToken = default);
    Task<IEnumerable<Person>> GetByBirthYearRangeAsync(int? startYear, int? endYear, CancellationToken cancellationToken = default);
    Task<IEnumerable<Person>> GetDeceasedAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Person>> GetLivingAsync(CancellationToken cancellationToken = default);
    Task<Person> CreateAsync(string name, string? bio = null, int? birthYear = null, int? deathYear = null, string? nationality = null, string? website = null, bool isComposer = false, bool isArranger = false, bool isProducer = false, CancellationToken cancellationToken = default);
    Task<Person> UpdateAsync(Guid id, string name, string? bio = null, int? birthYear = null, int? deathYear = null, string? nationality = null, string? website = null, bool isComposer = false, bool isArranger = false, bool isProducer = false, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default);
    
    // Additional methods for MediatR CRUD operations
    Task<bool> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> IsPersonInUseAsync(Guid id, CancellationToken cancellationToken = default);
}