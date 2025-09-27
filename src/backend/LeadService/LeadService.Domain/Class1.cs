using LeadService.Domain.Enums;
using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;
using LeadService.Domain.ValueObjects;

namespace LeadService.Domain.Entities;

public class LeadSheet
{
    private readonly List<IDomainEvent> _domainEvents = new();

    // Identity
    public Guid Id { get; private set; }

    // Basic Information
    public string Title { get; private set; } = string.Empty;
    public string Composer { get; private set; } = string.Empty;
    public string? Arranger { get; private set; }
    public string? Lyricist { get; private set; }

    // Musical Properties
    public Genre Genre { get; private set; }
    public MusicalKey KeySignature { get; private set; } = null!;
    public int? Tempo { get; private set; }
    public string? TimeSignature { get; private set; }
    public DifficultyLevel Difficulty { get; private set; }
    public int? DurationSeconds { get; private set; }

    // Content & Description
    public string? Description { get; private set; }
    public string? ChordProgression { get; private set; }
    public string? Form { get; private set; } // AABA, Blues, etc.

    // Files & Media
    public FileReference? MainFile { get; private set; }
    public FileReference? AudioPreview { get; private set; }
    public FileReference? Thumbnail { get; private set; }

    // Business Properties
    public Money Price { get; private set; } = Money.Free();
    public bool IsPublished { get; private set; }
    public bool IsFree => Price.IsFree;
    public LicenseType LicenseType { get; private set; }

    // Ownership & Metadata
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public int Version { get; private set; }

    // Statistics
    public int DownloadCount { get; private set; }
    public int ViewCount { get; private set; }
    public decimal AverageRating { get; private set; }
    public int RatingCount { get; private set; }

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private LeadSheet() { }

    // Factory method for creating new leadsheet
    public static LeadSheet Create(
        string title,
        string composer,
        Genre genre,
        string keySignature,
        DifficultyLevel difficulty,
        Guid createdBy,
        string? arranger = null,
        string? lyricist = null,
        string? description = null,
        decimal price = 0,
        string currency = "USD",
        LicenseType licenseType = LicenseType.Personal)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title cannot be null or empty");

        if (string.IsNullOrWhiteSpace(composer))
            throw new DomainException("Composer cannot be null or empty");

        if (createdBy == Guid.Empty)
            throw new DomainException("CreatedBy cannot be empty");

        var leadSheet = new LeadSheet
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Composer = composer.Trim(),
            Arranger = arranger?.Trim(),
            Lyricist = lyricist?.Trim(),
            Genre = genre,
            KeySignature = MusicalKey.Create(keySignature),
            Difficulty = difficulty,
            Description = description?.Trim(),
            Price = Money.Create(price, currency),
            LicenseType = licenseType,
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Version = 1
        };

        leadSheet.AddDomainEvent(new LeadSheetCreatedEvent(
            leadSheet.Id,
            leadSheet.Title,
            leadSheet.Composer,
            leadSheet.CreatedBy,
            leadSheet.CreatedAt));

        return leadSheet;
    }

    // Business Methods
    public void UpdateBasicInfo(
        string title,
        string composer,
        string? arranger = null,
        string? lyricist = null,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title cannot be null or empty");

        if (string.IsNullOrWhiteSpace(composer))
            throw new DomainException("Composer cannot be null or empty");

        Title = title.Trim();
        Composer = composer.Trim();
        Arranger = arranger?.Trim();
        Lyricist = lyricist?.Trim();
        Description = description?.Trim();
        
        UpdateTimestamp();
    }

    public void UpdateMusicalProperties(
        Genre genre,
        string keySignature,
        DifficultyLevel difficulty,
        int? tempo = null,
        string? timeSignature = null,
        int? durationSeconds = null,
        string? chordProgression = null,
        string? form = null)
    {
        if (tempo.HasValue && tempo.Value <= 0)
            throw new DomainException("Tempo must be greater than zero");

        if (durationSeconds.HasValue && durationSeconds.Value <= 0)
            throw new DomainException("Duration must be greater than zero");

        Genre = genre;
        KeySignature = MusicalKey.Create(keySignature);
        Difficulty = difficulty;
        Tempo = tempo;
        TimeSignature = timeSignature?.Trim();
        DurationSeconds = durationSeconds;
        ChordProgression = chordProgression?.Trim();
        Form = form?.Trim();
        
        UpdateTimestamp();
    }

    public void UpdatePricing(decimal price, string currency = "USD", LicenseType licenseType = LicenseType.Personal)
    {
        Price = Money.Create(price, currency);
        LicenseType = licenseType;
        
        UpdateTimestamp();
    }

    public void Publish()
    {
        if (IsPublished)
            throw new DomainException("LeadSheet is already published");

        if (MainFile == null)
            throw new DomainException("Cannot publish leadsheet without a main file");

        IsPublished = true;
        UpdateTimestamp();

        AddDomainEvent(new LeadSheetPublishedEvent(Id, Title, Price, CreatedBy, DateTime.UtcNow));
    }

    public void Unpublish()
    {
        if (!IsPublished)
            throw new DomainException("LeadSheet is not published");

        IsPublished = false;
        UpdateTimestamp();
    }

    public void SetMainFile(Guid fileId, string objectKey, string? url = null, string? contentType = null, long? fileSize = null)
    {
        var fileReference = FileReference.Create(fileId, objectKey, url, contentType, fileSize);
        MainFile = fileReference;
        UpdateTimestamp();

        AddDomainEvent(new LeadSheetFileUploadedEvent(Id, fileReference, "main", CreatedBy, DateTime.UtcNow));
    }

    public void SetAudioPreview(Guid fileId, string objectKey, string? url = null, string? contentType = null, long? fileSize = null)
    {
        var fileReference = FileReference.Create(fileId, objectKey, url, contentType, fileSize);
        AudioPreview = fileReference;
        UpdateTimestamp();

        AddDomainEvent(new LeadSheetFileUploadedEvent(Id, fileReference, "audio", CreatedBy, DateTime.UtcNow));
    }

    public void SetThumbnail(Guid fileId, string objectKey, string? url = null, string? contentType = null, long? fileSize = null)
    {
        var fileReference = FileReference.Create(fileId, objectKey, url, contentType, fileSize);
        Thumbnail = fileReference;
        UpdateTimestamp();

        AddDomainEvent(new LeadSheetFileUploadedEvent(Id, fileReference, "thumbnail", CreatedBy, DateTime.UtcNow));
    }

    public void RemoveMainFile()
    {
        if (IsPublished)
            throw new DomainException("Cannot remove main file from published leadsheet");

        MainFile = null;
        UpdateTimestamp();
    }

    public void RemoveAudioPreview()
    {
        AudioPreview = null;
        UpdateTimestamp();
    }

    public void RemoveThumbnail()
    {
        Thumbnail = null;
        UpdateTimestamp();
    }

    public void IncrementViewCount()
    {
        ViewCount++;
        UpdateTimestamp();
    }

    public void IncrementDownloadCount()
    {
        DownloadCount++;
        UpdateTimestamp();
    }

    public void UpdateRating(decimal averageRating, int ratingCount)
    {
        if (averageRating < 0 || averageRating > 5)
            throw new DomainException("Average rating must be between 0 and 5");

        if (ratingCount < 0)
            throw new DomainException("Rating count cannot be negative");

        AverageRating = averageRating;
        RatingCount = ratingCount;
        UpdateTimestamp();
    }

    // Helper Methods
    private void UpdateTimestamp()
    {
        UpdatedAt = DateTime.UtcNow;
        Version++;
    }

    private void AddDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    public bool HasMainFile => MainFile != null;
    public bool HasAudioPreview => AudioPreview != null;
    public bool HasThumbnail => Thumbnail != null;
    public bool IsComplete => HasMainFile && !string.IsNullOrWhiteSpace(Title) && !string.IsNullOrWhiteSpace(Composer);
    public bool CanBePublished => IsComplete && !IsPublished;
}
