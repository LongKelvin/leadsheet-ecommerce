using LeadService.Domain.Entities;

namespace LeadService.Domain.Interfaces;

public interface IPersonRepository
{
    Task<List<Person>> SearchAsync(string searchTerm, int take = 10, int skip = 0, CancellationToken cancellationToken = default);
    Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Person?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<Person> AddAsync(Person person, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}