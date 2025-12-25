using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Junction entity for LeadSheet-Tag many-to-many relationship
/// Enables flexible tagging with metadata about the relationship
/// </summary>
public class LeadSheetTag
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public Guid TagId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public Guid CreatedBy { get; private set; } // User who added the tag
    public bool IsSystemGenerated { get; private set; } // Auto-generated vs user-added
    public int Relevance { get; private set; } // 1-100 relevance score
    
    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;
    public Tag Tag { get; private set; } = null!;

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private LeadSheetTag() { }

    public static LeadSheetTag Create(
        Guid leadSheetId,
        Guid tagId,
        Guid createdBy,
        bool isSystemGenerated = false,
        int relevance = 100)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        if (tagId == Guid.Empty)
            throw new DomainException("TagId cannot be empty");

        if (createdBy == Guid.Empty)
            throw new DomainException("CreatedBy cannot be empty");

        if (relevance < 1 || relevance > 100)
            throw new DomainException("Relevance must be between 1 and 100");

        var leadSheetTag = new LeadSheetTag
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            TagId = tagId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = createdBy,
            IsSystemGenerated = isSystemGenerated,
            Relevance = relevance
        };

        leadSheetTag._domainEvents.Add(new LeadSheetTaggedEvent(
            leadSheetTag.Id, 
            leadSheetId, 
            tagId, 
            createdBy, 
            isSystemGenerated));

        return leadSheetTag;
    }

    public void UpdateRelevance(int newRelevance)
    {
        if (newRelevance < 1 || newRelevance > 100)
            throw new DomainException("Relevance must be between 1 and 100");

        if (Relevance == newRelevance) return;

        var oldRelevance = Relevance;
        Relevance = newRelevance;

        _domainEvents.Add(new LeadSheetTagRelevanceUpdatedEvent(
            Id, 
            LeadSheetId, 
            TagId, 
            oldRelevance, 
            newRelevance));
    }

    public void MarkAsSystemGenerated()
    {
        if (IsSystemGenerated) return;

        IsSystemGenerated = true;
        
        _domainEvents.Add(new LeadSheetTagMarkedSystemGeneratedEvent(Id, LeadSheetId, TagId));
    }

    public void MarkAsUserGenerated()
    {
        if (!IsSystemGenerated) return;

        IsSystemGenerated = false;
        
        _domainEvents.Add(new LeadSheetTagMarkedUserGeneratedEvent(Id, LeadSheetId, TagId));
    }

    // Factory methods for common scenarios
    public static LeadSheetTag CreateUserTag(Guid leadSheetId, Guid tagId, Guid userId, int relevance = 100)
    {
        return Create(leadSheetId, tagId, userId, isSystemGenerated: false, relevance);
    }

    public static LeadSheetTag CreateSystemTag(Guid leadSheetId, Guid tagId, Guid systemUserId, int relevance = 80)
    {
        return Create(leadSheetId, tagId, systemUserId, isSystemGenerated: true, relevance);
    }

    // Computed properties
    public bool IsHighRelevance => Relevance >= 80;
    public bool IsMediumRelevance => Relevance >= 50 && Relevance < 80;
    public bool IsLowRelevance => Relevance < 50;

    public string GetRelevanceLevel()
    {
        return Relevance switch
        {
            >= 90 => "Very High",
            >= 70 => "High",
            >= 50 => "Medium",
            >= 30 => "Low",
            _ => "Very Low"
        };
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

// LeadSheet-Tag relationship events
public record LeadSheetTaggedEvent(
    Guid LeadSheetTagId, 
    Guid LeadSheetId, 
    Guid TagId, 
    Guid CreatedBy, 
    bool IsSystemGenerated) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetTagRelevanceUpdatedEvent(
    Guid LeadSheetTagId, 
    Guid LeadSheetId, 
    Guid TagId, 
    int OldRelevance, 
    int NewRelevance) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetTagMarkedSystemGeneratedEvent(
    Guid LeadSheetTagId, 
    Guid LeadSheetId, 
    Guid TagId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetTagMarkedUserGeneratedEvent(
    Guid LeadSheetTagId, 
    Guid LeadSheetId, 
    Guid TagId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}