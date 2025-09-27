using LeadService.Domain.Enums;
using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;
using LeadService.Domain.ValueObjects;

namespace LeadService.Domain.Entities;

public class LeadSheet
{
    private readonly List<IDomainEvent> _domainEvents = new();
    private readonly List<string> _tags = new();
    private readonly Dictionary<FileType, FileReference> _files = new();

    // Identity
    public Guid Id { get; private set; }

    // Basic Information
    public string Title { get; private set; } = string.Empty;
    public string Composer { get; private set; } = string.Empty;
    public string? Arranger { get; private set; }
    public string? Lyricist { get; private set; }

    // Musical Properties
    public Genre Genre { get; private set; }
    public Category Category { get; private set; }
    public MusicalKey KeySignature { get; private set; } = null!;
    public int? Tempo { get; private set; }
    public string? TimeSignature { get; private set; }
    public DifficultyLevel Difficulty { get; private set; }
    public int? DurationSeconds { get; private set; }

    // Content & Description
    public string? Description { get; private set; }
    public string? ChordProgression { get; private set; }
    public string? Form { get; private set; } // AABA, Blues, etc.
    public IReadOnlyList<string> Tags => _tags.AsReadOnly();

    // Files & Media (Updated for multiple file types)
    public IReadOnlyDictionary<FileType, FileReference> Files => _files.AsReadOnly();
    public FileReference? MainFile => _files.GetValueOrDefault(FileType.MainPdf);
    public FileReference? AudioPreview => _files.GetValueOrDefault(FileType.AudioPreview);
    public FileReference? PdfPreview => _files.GetValueOrDefault(FileType.PdfPreview);
    public FileReference? Thumbnail => _files.GetValueOrDefault(FileType.Thumbnail);

    // Business Properties (Updated with FlexiblePricing)
    public FlexiblePricing Pricing { get; private set; } = FlexiblePricing.Free();
    public decimal CurrentPrice => Pricing.CurrentPrice;
    public bool IsFree => Pricing.IsFree;
    public bool HasDiscount => Pricing.HasDiscount;
    public LicenseType LicenseType { get; private set; }

    // Visibility & Access Control (New)
    public Visibility Visibility { get; private set; }
    public bool IsPublished { get; private set; }
    public bool IsPublic => Visibility == Visibility.Public && IsPublished;
    public bool IsDraft => Visibility == Visibility.Draft;

    // Preview System (New)
    public bool HasPdfPreview => _files.ContainsKey(FileType.PdfPreview);
    public bool HasAudioPreview => _files.ContainsKey(FileType.AudioPreview);
    public int? PreviewPageCount { get; private set; } // For PDF previews
    public int? PreviewDurationSeconds { get; private set; } // For audio previews

    // Copyright & Legal (New)
    public string? CopyrightNotice { get; private set; }
    public string? Publisher { get; private set; }
    public int? PublicationYear { get; private set; }
    public bool IsPublicDomain { get; private set; }

    // Ownership & Metadata
    public Guid CreatedBy { get; private set; } // This handles the "seller" role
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
        Category category,
        string keySignature,
        DifficultyLevel difficulty,
        Guid createdBy,
        string? arranger = null,
        string? lyricist = null,
        string? description = null,
        decimal basePrice = 0,
        string currency = "USD",
        LicenseType licenseType = LicenseType.Personal,
        Visibility visibility = Visibility.Draft)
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
            Category = category,
            KeySignature = MusicalKey.Create(keySignature),
            Difficulty = difficulty,
            Description = description?.Trim(),
            Pricing = FlexiblePricing.Create(basePrice, currency),
            LicenseType = licenseType,
            Visibility = visibility,
            IsPublished = false,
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
        Category category,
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
        Category = category;
        KeySignature = MusicalKey.Create(keySignature);
        Difficulty = difficulty;
        Tempo = tempo;
        TimeSignature = timeSignature?.Trim();
        DurationSeconds = durationSeconds;
        ChordProgression = chordProgression?.Trim();
        Form = form?.Trim();
        
        UpdateTimestamp();
    }

    // Enhanced Pricing Methods
    public void UpdatePricing(decimal basePrice, string currency = "USD", LicenseType licenseType = LicenseType.Personal)
    {
        Pricing = FlexiblePricing.Create(basePrice, currency);
        LicenseType = licenseType;
        UpdateTimestamp();
    }

    public void SetDiscount(decimal discountPrice, DateTime? validFrom = null, DateTime? validTo = null, string? reason = null)
    {
        Pricing = Pricing.SetDiscount(discountPrice, validFrom, validTo, reason);
        UpdateTimestamp();
    }

    public void RemoveDiscount()
    {
        Pricing = Pricing.RemoveDiscount();
        UpdateTimestamp();
    }

    // Enhanced File Management
    public void AddFile(FileReference fileReference)
    {
        if (fileReference == null)
            throw new DomainException("File reference cannot be null");

        _files[fileReference.FileType] = fileReference;
        
        // Auto-set main file if it's the first PDF
        if (fileReference.FileType == FileType.MainPdf)
        {
            AddDomainEvent(new LeadSheetFileUploadedEvent(Id, fileReference, fileReference.FileType.ToString(), CreatedBy, DateTime.UtcNow));
        }
        
        UpdateTimestamp();
    }

    public void RemoveFile(FileType fileType)
    {
        _files.Remove(fileType);
        UpdateTimestamp();
    }

    // Tags Management
    public void AddTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return;

        var normalizedTag = tag.Trim().ToLowerInvariant();
        if (!_tags.Contains(normalizedTag))
        {
            _tags.Add(normalizedTag);
            UpdateTimestamp();
        }
    }

    public void RemoveTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return;

        var normalizedTag = tag.Trim().ToLowerInvariant();
        if (_tags.Remove(normalizedTag))
        {
            UpdateTimestamp();
        }
    }

    public void SetTags(IEnumerable<string> tags)
    {
        _tags.Clear();
        foreach (var tag in tags.Where(t => !string.IsNullOrWhiteSpace(t)))
        {
            _tags.Add(tag.Trim().ToLowerInvariant());
        }
        UpdateTimestamp();
    }

    // Visibility and Publishing
    public void SetVisibility(Visibility visibility)
    {
        if (visibility == Visibility.Public && !IsComplete)
            throw new DomainException("Cannot set public visibility for incomplete leadsheet");

        Visibility = visibility;
        UpdateTimestamp();
    }

    public void Publish()
    {
        if (!IsComplete)
            throw new DomainException("Cannot publish incomplete leadsheet");

        if (!HasMainFile)
            throw new DomainException("Cannot publish leadsheet without main PDF file");

        IsPublished = true;
        if (Visibility == Visibility.Draft)
            Visibility = Visibility.Public;

        AddDomainEvent(new LeadSheetPublishedEvent(Id, Title, Money.Create(Pricing.CurrentPrice, Pricing.Currency), CreatedBy, DateTime.UtcNow));
        UpdateTimestamp();
    }

    public void Unpublish(string? reason = null)
    {
        IsPublished = false;
        UpdateTimestamp();
    }

    // Preview Management
    public void SetPreviewInfo(int? pdfPreviewPages = null, int? audioPreviewSeconds = null)
    {
        if (pdfPreviewPages.HasValue && pdfPreviewPages.Value <= 0)
            throw new DomainException("PDF preview page count must be greater than zero");

        if (audioPreviewSeconds.HasValue && audioPreviewSeconds.Value <= 0)
            throw new DomainException("Audio preview duration must be greater than zero");

        PreviewPageCount = pdfPreviewPages;
        PreviewDurationSeconds = audioPreviewSeconds;
        UpdateTimestamp();
    }

    // Copyright and Legal
    public void SetCopyrightInfo(string? copyrightNotice, string? publisher = null, int? publicationYear = null, bool isPublicDomain = false)
    {
        if (publicationYear.HasValue && (publicationYear.Value < 1000 || publicationYear.Value > DateTime.UtcNow.Year + 10))
            throw new DomainException("Publication year must be a valid year");

        CopyrightNotice = copyrightNotice?.Trim();
        Publisher = publisher?.Trim();
        PublicationYear = publicationYear;
        IsPublicDomain = isPublicDomain;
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

    // Enhanced Business Logic Properties
    public bool HasMainFile => _files.ContainsKey(FileType.MainPdf);
    public bool HasAnyPreview => HasPdfPreview || HasAudioPreview;
    public bool IsComplete => HasMainFile && !string.IsNullOrWhiteSpace(Title) && !string.IsNullOrWhiteSpace(Composer);
    public bool CanBePublished => IsComplete && !IsPublished;
    public bool CanBeSold => IsComplete && IsPublished && !IsFree;
    public bool IsDiscoverable => IsPublished && (Visibility == Visibility.Public);
}
