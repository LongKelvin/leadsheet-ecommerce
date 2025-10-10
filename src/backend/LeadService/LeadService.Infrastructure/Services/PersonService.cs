using LeadService.Application.Interfaces;
using LeadService.Domain.Entities;
using LeadService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LeadService.Infrastructure.Services;

/// <summary>
/// Service implementation for Person management operations
/// </summary>
public class PersonService : IPersonService
{
    private readonly LeadServiceDbContext _context;
    private readonly ILogger<PersonService> _logger;

    public PersonService(LeadServiceDbContext context, ILogger<PersonService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.People
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Person?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _context.People
            .FirstOrDefaultAsync(p => p.Name == name, cancellationToken);
    }

    public async Task<IEnumerable<Person>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.People.AsQueryable();
        
        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }
        
        return await query
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Person>> SearchByNameAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        return await _context.People
            .Where(p => p.Name.Contains(searchTerm))
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Person>> GetByNationalityAsync(string nationality, CancellationToken cancellationToken = default)
    {
        return await _context.People
            .Where(p => p.Nationality == nationality)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Person>> GetByBirthYearRangeAsync(int? startYear, int? endYear, CancellationToken cancellationToken = default)
    {
        var query = _context.People.AsQueryable();

        if (startYear.HasValue)
        {
            query = query.Where(p => p.BirthYear >= startYear.Value);
        }

        if (endYear.HasValue)
        {
            query = query.Where(p => p.BirthYear <= endYear.Value);
        }

        return await query
            .OrderBy(p => p.BirthYear)
            .ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Person>> GetDeceasedAsync(CancellationToken cancellationToken = default)
    {
        return await _context.People
            .Where(p => p.DeathYear != null)
            .OrderBy(p => p.DeathYear)
            .ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Person>> GetLivingAsync(CancellationToken cancellationToken = default)
    {
        return await _context.People
            .Where(p => p.DeathYear == null)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Person> CreateAsync(string name, string? bio = null, int? birthYear = null, int? deathYear = null, string? nationality = null, string? website = null, bool isComposer = false, bool isArranger = false, bool isProducer = false, CancellationToken cancellationToken = default)
    {
        var person = Person.Create(name, bio, birthYear, deathYear, nationality, website, isComposer, isArranger, isProducer);

        _context.People.Add(person);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created person {PersonName} with ID {PersonId}", name, person.Id);
        return person;
    }

    public async Task<Person> UpdateAsync(Guid id, string name, string? bio = null, int? birthYear = null, int? deathYear = null, string? nationality = null, string? website = null, bool isComposer = false, bool isArranger = false, bool isProducer = false, CancellationToken cancellationToken = default)
    {
        var person = await GetByIdAsync(id, cancellationToken);
        if (person == null)
        {
            throw new InvalidOperationException($"Person with ID {id} not found");
        }

        person.UpdateInfo(name, bio, birthYear, deathYear, nationality, website, isComposer, isArranger, isProducer);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated person {PersonName} with ID {PersonId}", name, person.Id);
        return person;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var person = await GetByIdAsync(id, cancellationToken);
        if (person == null)
        {
            return false;
        }

        // Check if person is used by any lead sheets
        var isUsed = await _context.LeadSheetPeople.AnyAsync(lsp => lsp.PersonId == id, cancellationToken);
        if (isUsed)
        {
            _logger.LogWarning("Cannot delete person {PersonName} with ID {PersonId} - they are associated with lead sheets", person.Name, id);
            return false;
        }

        _context.People.Remove(person);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted person {PersonName} with ID {PersonId}", person.Name, person.Id);
        return true;
    }

    public async Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _context.People.AnyAsync(p => p.Name == name, cancellationToken);
    }

    public async Task<bool> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var person = await GetByIdAsync(id, cancellationToken);
        if (person == null)
        {
            return false;
        }

        person.SetActiveStatus(isActive);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Set active status for person {PersonName} with ID {PersonId} to {IsActive}", person.Name, id, isActive);
        return true;
    }

    public async Task<bool> IsPersonInUseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Check if person is used by any lead sheets
        return await _context.LeadSheetPeople.AnyAsync(lsp => lsp.PersonId == id, cancellationToken);
    }
}