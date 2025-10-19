using LeadService.Domain.Entities;

namespace LeadService.Domain.Interfaces;

public interface IMusicalKeyRepository
{
    Task<List<MusicalKey>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<MusicalKey?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MusicalKey?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
}