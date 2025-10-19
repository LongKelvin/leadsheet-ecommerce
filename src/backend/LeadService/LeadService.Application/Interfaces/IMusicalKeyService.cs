using LeadService.Domain.Entities;

namespace LeadService.Application.Interfaces;

/// <summary>
/// Service interface for MusicalKey management operations
/// Provides CRUD operations and business logic for musical keys
/// </summary>
public interface IMusicalKeyService
{
    Task<MusicalKey?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MusicalKey?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IEnumerable<MusicalKey>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<IEnumerable<MusicalKey>> GetMajorKeysAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<MusicalKey>> GetMinorKeysAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<MusicalKey>> GetKeysByAccidentalsAsync(int sharpsFlats, CancellationToken cancellationToken = default);
    Task<MusicalKey> CreateAsync(string keyLetter, string mode, int sharpsFlats, CancellationToken cancellationToken = default);
    Task ActivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string keyLetter, string mode, CancellationToken cancellationToken = default);
    Task<MusicalKey?> GetByKeySignatureAsync(string keySignature, CancellationToken cancellationToken = default);
    
    // Additional methods for MediatR CRUD operations
    Task<MusicalKey> UpdateAsync(Guid id, string keyLetter, string mode, int sharpsFlats, CancellationToken cancellationToken = default);
    Task<bool> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
    Task<bool> IsMusicalKeyInUseAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<MusicalKey>> GetByModeAsync(string mode, CancellationToken cancellationToken = default);
}