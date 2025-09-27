using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Genre entity for dynamic music genre classification
/// Replaces static Genre enum with flexible, hierarchical system
/// </summary>
public class Genre
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid? ParentGenreId { get; private set; }
    public Genre? ParentGenre { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int DisplayOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Navigation properties
    private readonly List<Genre> _subGenres = new();
    public IReadOnlyCollection<Genre> SubGenres => _subGenres.AsReadOnly();

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private Genre() { }

    public static Genre Create(string name, string? description = null, Guid? parentGenreId = null, int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Genre name cannot be null or empty");

        if (name.Length > 100)
            throw new DomainException("Genre name cannot exceed 100 characters");

        var genre = new Genre
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Description = description?.Trim(),
            ParentGenreId = parentGenreId,
            IsActive = true,
            DisplayOrder = displayOrder,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        genre._domainEvents.Add(new GenreCreatedEvent(genre.Id, genre.Name, genre.ParentGenreId));
        return genre;
    }

    public void Update(string name, string? description = null, int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Genre name cannot be null or empty");

        if (name.Length > 100)
            throw new DomainException("Genre name cannot exceed 100 characters");

        var oldName = Name;
        Name = name.Trim();
        Description = description?.Trim();
        DisplayOrder = displayOrder;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new GenreUpdatedEvent(Id, Name, oldName));
    }

    public void Activate()
    {
        if (IsActive) return;

        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
        _domainEvents.Add(new GenreActivatedEvent(Id, Name));
    }

    public void Deactivate()
    {
        if (!IsActive) return;

        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
        _domainEvents.Add(new GenreDeactivatedEvent(Id, Name));
    }

    public bool IsTopLevel => ParentGenreId == null;
    public bool HasSubGenres => _subGenres.Any();

    public void ClearDomainEvents() => _domainEvents.Clear();

    // Static factory methods for common genres (can be seeded)
    public static Genre Jazz() => Create("Jazz", "American musical style characterized by swing and blue notes");
    public static Genre Classical() => Create("Classical", "Traditional Western art music");
    public static Genre Blues() => Create("Blues", "Musical genre originated in Deep South");
    public static Genre Rock() => Create("Rock", "Popular music genre that originated in 1950s");
    public static Genre Pop() => Create("Pop", "Mainstream popular music");
}