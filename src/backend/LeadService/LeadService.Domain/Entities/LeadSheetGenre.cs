using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Junction entity for LeadSheet-Genre many-to-many relationship
/// Enables multiple genre classification with primary/secondary distinction
/// </summary>
public class LeadSheetGenre
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public Guid GenreId { get; private set; }
    public bool IsPrimary { get; private set; } // Primary genre vs secondary genres
    public int DisplayOrder { get; private set; } // Order for display purposes
    public DateTime CreatedAt { get; private set; }
    public Guid CreatedBy { get; private set; } // User who classified the genre
    
    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;
    public Genre Genre { get; private set; } = null!;

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private LeadSheetGenre() { }

    public static LeadSheetGenre Create(
        Guid leadSheetId,
        Guid genreId,
        Guid createdBy,
        bool isPrimary = false,
        int displayOrder = 0)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        if (genreId == Guid.Empty)
            throw new DomainException("GenreId cannot be empty");

        if (createdBy == Guid.Empty)
            throw new DomainException("CreatedBy cannot be empty");

        if (displayOrder < 0)
            throw new DomainException("DisplayOrder cannot be negative");

        var leadSheetGenre = new LeadSheetGenre
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            GenreId = genreId,
            IsPrimary = isPrimary,
            DisplayOrder = displayOrder,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = createdBy
        };

        leadSheetGenre._domainEvents.Add(new LeadSheetGenreClassifiedEvent(
            leadSheetGenre.Id, 
            leadSheetId, 
            genreId, 
            isPrimary, 
            createdBy));

        return leadSheetGenre;
    }

    public void SetAsPrimary()
    {
        if (IsPrimary) return;

        IsPrimary = true;
        
        _domainEvents.Add(new LeadSheetGenreSetPrimaryEvent(Id, LeadSheetId, GenreId));
    }

    public void SetAsSecondary()
    {
        if (!IsPrimary) return;

        IsPrimary = false;
        
        _domainEvents.Add(new LeadSheetGenreSetSecondaryEvent(Id, LeadSheetId, GenreId));
    }

    public void UpdateDisplayOrder(int newOrder)
    {
        if (newOrder < 0)
            throw new DomainException("DisplayOrder cannot be negative");

        if (DisplayOrder == newOrder) return;

        var oldOrder = DisplayOrder;
        DisplayOrder = newOrder;

        _domainEvents.Add(new LeadSheetGenreOrderUpdatedEvent(
            Id, 
            LeadSheetId, 
            GenreId, 
            oldOrder, 
            newOrder));
    }

    // Factory methods for common scenarios
    public static LeadSheetGenre CreatePrimary(Guid leadSheetId, Guid genreId, Guid userId)
    {
        return Create(leadSheetId, genreId, userId, isPrimary: true, displayOrder: 0);
    }

    public static LeadSheetGenre CreateSecondary(Guid leadSheetId, Guid genreId, Guid userId, int displayOrder = 1)
    {
        return Create(leadSheetId, genreId, userId, isPrimary: false, displayOrder);
    }

    // Helper methods for genre relationship management
    public static List<LeadSheetGenre> CreateGenreClassification(
        Guid leadSheetId, 
        Guid userId,
        Guid primaryGenreId, 
        params Guid[] secondaryGenreIds)
    {
        var genres = new List<LeadSheetGenre>
        {
            CreatePrimary(leadSheetId, primaryGenreId, userId)
        };

        for (int i = 0; i < secondaryGenreIds.Length; i++)
        {
            genres.Add(CreateSecondary(leadSheetId, secondaryGenreIds[i], userId, i + 1));
        }

        return genres;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

// LeadSheet-Genre relationship events
public record LeadSheetGenreClassifiedEvent(
    Guid LeadSheetGenreId, 
    Guid LeadSheetId, 
    Guid GenreId, 
    bool IsPrimary, 
    Guid CreatedBy) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetGenreSetPrimaryEvent(
    Guid LeadSheetGenreId, 
    Guid LeadSheetId, 
    Guid GenreId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetGenreSetSecondaryEvent(
    Guid LeadSheetGenreId, 
    Guid LeadSheetId, 
    Guid GenreId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetGenreOrderUpdatedEvent(
    Guid LeadSheetGenreId, 
    Guid LeadSheetId, 
    Guid GenreId, 
    int OldOrder, 
    int NewOrder) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}