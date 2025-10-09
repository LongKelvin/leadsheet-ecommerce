using LeadService.Domain.Entities;

namespace LeadService.Domain.Interfaces;

public interface IGenreRepository
{
    Task<List<Genre>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<Genre?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Genre?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
}