using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Person entity representing composers, arrangers, lyricists, and other music creators
/// Replaces string-based composer/arranger fields with proper relationships
/// </summary>
public class Person
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Bio { get; private set; }
    public int? BirthYear { get; private set; }
    public int? DeathYear { get; private set; }
    public string? Nationality { get; private set; }
    public string? Website { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private Person() { }

    public static Person Create(string name, string? bio = null, int? birthYear = null, 
        int? deathYear = null, string? nationality = null, string? website = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Person name cannot be null or empty");

        if (name.Length > 255)
            throw new DomainException("Person name cannot exceed 255 characters");

        if (birthYear.HasValue && (birthYear < 1000 || birthYear > DateTime.UtcNow.Year))
            throw new DomainException("Birth year must be between 1000 and current year");

        if (deathYear.HasValue && birthYear.HasValue && deathYear < birthYear)
            throw new DomainException("Death year cannot be before birth year");

        if (website != null && !Uri.TryCreate(website, UriKind.Absolute, out _))
            throw new DomainException("Website must be a valid URL");

        var person = new Person
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Bio = bio?.Trim(),
            BirthYear = birthYear,
            DeathYear = deathYear,
            Nationality = nationality?.Trim(),
            Website = website?.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        person._domainEvents.Add(new PersonCreatedEvent(person.Id, person.Name, person.Bio));
        return person;
    }

    public void UpdateInfo(string name, string? bio = null, int? birthYear = null, 
        int? deathYear = null, string? nationality = null, string? website = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Person name cannot be null or empty");

        if (name.Length > 255)
            throw new DomainException("Person name cannot exceed 255 characters");

        var originalName = Name;
        var originalBio = Bio;
        
        Name = name.Trim();
        Bio = bio?.Trim();
        BirthYear = birthYear;
        DeathYear = deathYear;
        Nationality = nationality?.Trim();
        Website = website?.Trim();
        UpdatedAt = DateTime.UtcNow;

        if (originalName != Name || originalBio != Bio)
        {
            _domainEvents.Add(new PersonUpdatedEvent(Id, Name, originalBio, Bio));
        }
    }

    public bool IsDeceased => DeathYear.HasValue;
    public int? Age
    {
        get
        {
            if (!BirthYear.HasValue) return null;
            var endYear = DeathYear ?? DateTime.UtcNow.Year;
            return endYear - BirthYear.Value;
        }
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}