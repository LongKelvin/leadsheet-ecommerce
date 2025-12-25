using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// LeadSheet copyright entity for legal information management
/// Separates copyright concerns from main leadsheet entity
/// </summary>
public class LeadSheetCopyright
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public string? CopyrightNotice { get; private set; }
    public string? Publisher { get; private set; }
    public int? PublicationYear { get; private set; }
    public bool IsPublicDomain { get; private set; }
    public string? CopyrightHolder { get; private set; }
    public string? RightsInfo { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private LeadSheetCopyright() { }

    public static LeadSheetCopyright Create(
        Guid leadSheetId,
        string? copyrightNotice = null,
        string? publisher = null,
        int? publicationYear = null,
        bool isPublicDomain = false,
        string? copyrightHolder = null,
        string? rightsInfo = null)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        if (publicationYear.HasValue && (publicationYear < 1000 || publicationYear > DateTime.UtcNow.Year))
            throw new DomainException("Publication year must be between 1000 and current year");

        var copyright = new LeadSheetCopyright
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            CopyrightNotice = copyrightNotice?.Trim(),
            Publisher = publisher?.Trim(),
            PublicationYear = publicationYear,
            IsPublicDomain = isPublicDomain,
            CopyrightHolder = copyrightHolder?.Trim(),
            RightsInfo = rightsInfo?.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        copyright._domainEvents.Add(new LeadSheetCopyrightCreatedEvent(copyright.Id, leadSheetId));
        return copyright;
    }

    public void Update(
        string? copyrightNotice = null,
        string? publisher = null,
        int? publicationYear = null,
        bool? isPublicDomain = null,
        string? copyrightHolder = null,
        string? rightsInfo = null)
    {
        if (publicationYear.HasValue && (publicationYear < 1000 || publicationYear > DateTime.UtcNow.Year))
            throw new DomainException("Publication year must be between 1000 and current year");

        CopyrightNotice = copyrightNotice?.Trim();
        Publisher = publisher?.Trim();
        PublicationYear = publicationYear;
        
        if (isPublicDomain.HasValue)
            IsPublicDomain = isPublicDomain.Value;
            
        CopyrightHolder = copyrightHolder?.Trim();
        RightsInfo = rightsInfo?.Trim();
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetCopyrightUpdatedEvent(Id, LeadSheetId));
    }

    public void MarkAsPublicDomain()
    {
        if (IsPublicDomain) return;

        IsPublicDomain = true;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetMarkedPublicDomainEvent(Id, LeadSheetId));
    }

    public void RemovePublicDomainStatus()
    {
        if (!IsPublicDomain) return;

        IsPublicDomain = false;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetPublicDomainRemovedEvent(Id, LeadSheetId));
    }

    // Computed properties
    public bool HasCopyrightInfo => 
        !string.IsNullOrWhiteSpace(CopyrightNotice) ||
        !string.IsNullOrWhiteSpace(Publisher) ||
        PublicationYear.HasValue ||
        !string.IsNullOrWhiteSpace(CopyrightHolder);

    public string GetCopyrightDisplay()
    {
        if (IsPublicDomain) return "Public Domain";
        if (!HasCopyrightInfo) return "Copyright information not available";

        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(CopyrightNotice))
            parts.Add(CopyrightNotice);

        if (PublicationYear.HasValue)
            parts.Add($"© {PublicationYear}");

        if (!string.IsNullOrWhiteSpace(CopyrightHolder))
            parts.Add(CopyrightHolder);

        if (!string.IsNullOrWhiteSpace(Publisher))
            parts.Add($"Published by {Publisher}");

        return string.Join(" | ", parts);
    }

    public bool IsLikelyCopyrighted
    {
        get
        {
            if (IsPublicDomain) return false;
            if (!PublicationYear.HasValue) return true; // Assume copyrighted if no date

            // In most countries, works enter public domain 70 years after author's death
            // For simplicity, assume 95 years from publication for corporate works
            return (DateTime.UtcNow.Year - PublicationYear.Value) < 95;
        }
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

// Copyright events
public record LeadSheetCopyrightCreatedEvent(Guid CopyrightId, Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetCopyrightUpdatedEvent(Guid CopyrightId, Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetMarkedPublicDomainEvent(Guid CopyrightId, Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetPublicDomainRemovedEvent(Guid CopyrightId, Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}