using LeadService.Domain.Enums;
using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;
using LeadService.Domain.ValueObjects;

namespace LeadService.Domain.Entities;

public class LeadSheet
{
    private readonly List<IDomainEvent> _domainEvents = new();
    private readonly List<LeadSheetPerson> _people = new();
    private readonly List<LeadSheetGenre> _genres = new();
    private readonly List<LeadSheetTag> _tags = new();
    private readonly List<LeadSheetFile> _files = new();

    // Identity
    public Guid Id { get; private set; }

    // Basic Information
    public string Title { get; private set; } = string.Empty;

    // Musical Properties - Using new normalized entities
    public Guid? MusicalKeyId { get; private set; }
    public MusicalKey? MusicalKey { get; private set; } // Navigation property
    public int? Tempo { get; private set; }
    public string? TimeSignature { get; private set; }
    public DifficultyLevel Difficulty { get; private set; }
    public int? DurationSeconds { get; private set; }

    // Content & Description
    public string? Description { get; private set; }
    public string? ChordProgression { get; private set; }
    public string? Form { get; private set; } // AABA, Blues, etc.

    // Relationships - Navigation Properties
    public IReadOnlyList<LeadSheetPerson> People => _people.AsReadOnly();
    public IReadOnlyList<LeadSheetGenre> Genres => _genres.AsReadOnly();
    public IReadOnlyList<LeadSheetTag> Tags => _tags.AsReadOnly();
    public IReadOnlyList<LeadSheetFile> Files => _files.AsReadOnly();

    // Derived properties for backward compatibility and convenience
    public LeadSheetPerson? PrimaryComposer => _people.FirstOrDefault(p => p.Role == PersonRole.Composer && p.IsPrimary);
    public LeadSheetPerson? PrimaryArranger => _people.FirstOrDefault(p => p.Role == PersonRole.Arranger && p.IsPrimary);
    public LeadSheetPerson? PrimaryLyricist => _people.FirstOrDefault(p => p.Role == PersonRole.Lyricist && p.IsPrimary);
    public LeadSheetGenre? PrimaryGenre => _genres.FirstOrDefault(g => g.IsPrimary);

    // File access helpers
    public LeadSheetFile? MainFile => _files.FirstOrDefault(f => f.FileType == FileType.MainPdf && f.IsCurrentVersion);
    public LeadSheetFile? AudioPreview => _files.FirstOrDefault(f => f.FileType == FileType.AudioPreview && f.IsCurrentVersion);
    public LeadSheetFile? PdfPreview => _files.FirstOrDefault(f => f.FileType == FileType.PdfPreview && f.IsCurrentVersion);
    public LeadSheetFile? Thumbnail => _files.FirstOrDefault(f => f.FileType == FileType.Thumbnail && f.IsCurrentVersion);

    // Related entities - One-to-One relationships
    public Guid? PricingId { get; private set; }
    public LeadSheetPricing? Pricing { get; private set; }

    public Guid? StatisticsId { get; private set; }
    public LeadSheetStatistics? Statistics { get; private set; }

    public Guid? CopyrightId { get; private set; }
    public LeadSheetCopyright? Copyright { get; private set; }

    // Business Properties - Backward compatibility
    public decimal CurrentPrice => Pricing?.CurrentPrice ?? 0m;
    public bool IsFree => Pricing?.IsFree ?? true;
    public bool HasDiscount => Pricing?.HasActiveDiscount ?? false;
    public LicenseType LicenseType { get; private set; }

    // Visibility & Access Control
    public Visibility Visibility { get; private set; }
    public bool IsPublished { get; private set; }
    public bool IsPublic => Visibility == Visibility.Public && IsPublished;
    public bool IsDraft => Visibility == Visibility.Draft;

    // Status for Draft workflow following UserService pattern
    public LeadSheetStatus Status { get; private set; } = LeadSheetStatus.Draft;

    // Preview System
    public bool HasPdfPreview => _files.Any(f => f.FileType == FileType.PdfPreview && f.IsCurrentVersion);
    public bool HasAudioPreview => _files.Any(f => f.FileType == FileType.AudioPreview && f.IsCurrentVersion);
    public int? PreviewPageCount { get; private set; } // For PDF previews
    public int? PreviewDurationSeconds { get; private set; } // For audio previews

    // Thumbnail and Preview URLs (direct access optimization for SheetImageService)
    public Guid? ThumbnailFileId { get; private set; } // Direct reference to thumbnail file
    public string? ThumbnailObjectKey { get; private set; } // MinIO storage path
    public string? ThumbnailUrl { get; private set; } // Public CDN/storage URL
    private readonly Dictionary<string, string> _previewUrls = new(); // Page-level preview URLs (e.g., "page-1" => "url")
    public IReadOnlyDictionary<string, string> PreviewUrls => _previewUrls;

    // Ownership & Metadata
    public Guid CreatedBy { get; private set; } // This handles the "seller" role
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public int Version { get; private set; }

    // Computed properties for statistics (delegated to Statistics entity)
    public int DownloadCount => Statistics?.DownloadCount ?? 0;
    public int ViewCount => Statistics?.ViewCount ?? 0;
    public decimal AverageRating => Statistics?.AverageRating ?? 0m;
    public int RatingCount => Statistics?.RatingCount ?? 0;

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private LeadSheet() { }

    // Factory method for creating new leadsheet with normalized entities
    public static LeadSheet Create(
        string title,
        string composerName, // This will be used to create/find Person entity
        Guid musicalKeyId,
        DifficultyLevel difficulty,
        Guid createdBy,
        string? description = null,
        decimal basePrice = 0,
        string currency = "USD",
        LicenseType licenseType = LicenseType.Personal,
        Visibility visibility = Visibility.Draft)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title cannot be null or empty");

        if (string.IsNullOrWhiteSpace(composerName))
            throw new DomainException("Composer name cannot be null or empty");

        if (musicalKeyId == Guid.Empty)
            throw new DomainException("MusicalKeyId cannot be empty");

        if (createdBy == Guid.Empty)
            throw new DomainException("CreatedBy cannot be empty");

        var leadSheet = new LeadSheet
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            MusicalKeyId = musicalKeyId,
            Difficulty = difficulty,
            Description = description?.Trim(),
            LicenseType = licenseType,
            Visibility = visibility,
            Status = LeadSheetStatus.Draft, // Always start in Draft status following UserService pattern
            IsPublished = false,
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Version = 1
        };

        // Create related entities
        leadSheet.PricingId = Guid.NewGuid();
        leadSheet.StatisticsId = Guid.NewGuid();

        leadSheet.AddDomainEvent(new LeadSheetCreatedEvent(
            leadSheet.Id,
            leadSheet.Title,
            composerName,
            leadSheet.CreatedBy,
            leadSheet.CreatedAt));

        return leadSheet;
    }

    // New overload for currency entity-based creation (without pricing parameters)
    public static LeadSheet CreateWithoutPricing(
        string title,
        string composerName,
        Guid musicalKeyId,
        DifficultyLevel difficulty,
        Guid createdBy,
        string? description = null,
        Visibility visibility = Visibility.Draft)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title cannot be null or empty");

        if (string.IsNullOrWhiteSpace(composerName))
            throw new DomainException("Composer name cannot be null or empty");

        if (musicalKeyId == Guid.Empty)
            throw new DomainException("MusicalKeyId cannot be empty");

        if (createdBy == Guid.Empty)
            throw new DomainException("CreatedBy cannot be empty");

        var leadSheet = new LeadSheet
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            MusicalKeyId = musicalKeyId,
            Difficulty = difficulty,
            Description = description?.Trim(),
            Visibility = visibility,
            Status = LeadSheetStatus.Draft, // Always start in Draft status following UserService pattern
            IsPublished = false,
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Version = 1
        };

        // Don't create PricingId here - will be set when pricing is created separately
        leadSheet.StatisticsId = Guid.NewGuid();

        leadSheet.AddDomainEvent(new LeadSheetCreatedEvent(
            leadSheet.Id,
            leadSheet.Title,
            composerName,
            leadSheet.CreatedBy,
            leadSheet.CreatedAt));

        return leadSheet;
    }

    // Business Methods
    public void UpdateBasicInfo(
        string title,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title cannot be null or empty");

        Title = title.Trim();
        Description = description?.Trim();

        UpdateTimestamp();
    }

    public void UpdateMusicalProperties(
        Guid musicalKeyId,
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

        MusicalKeyId = musicalKeyId;
        Difficulty = difficulty;
        Tempo = tempo;
        TimeSignature = timeSignature?.Trim();
        DurationSeconds = durationSeconds;
        ChordProgression = chordProgression?.Trim();
        Form = form?.Trim();

        UpdateTimestamp();
    }

    // Enhanced Pricing Methods
    public void AssociatePricing(LeadSheetPricing pricing, LicenseType licenseType = LicenseType.Personal)
    {
        if (pricing == null)
            throw new DomainException("Pricing cannot be null");

        PricingId = pricing.Id;
        LicenseType = licenseType;
        UpdateTimestamp();
    }

    // Alias method for command handlers
    public void SetPricing(LeadSheetPricing pricing, LicenseType licenseType = LicenseType.Personal)
    {
        AssociatePricing(pricing, licenseType);
    }

    public void UpdatePricing(decimal basePrice, string currency = "USD", LicenseType licenseType = LicenseType.Personal)
    {
        // This should be handled by the application layer by creating/updating the LeadSheetPricing entity
        // The leadsheet just tracks the pricing relationship via PricingId
        LicenseType = licenseType;
        UpdateTimestamp();
    }

    public void UpdateLicenseType(LicenseType licenseType)
    {
        LicenseType = licenseType;
        UpdateTimestamp();
    }

    public void SetDiscount(decimal discountPrice, DateTime? validFrom = null, DateTime? validTo = null, string? reason = null)
    {
        // This should be handled by the application layer by updating the Pricing entity directly
        // The leadsheet just tracks the pricing relationship
        UpdateTimestamp();
    }

    public void RemoveDiscount()
    {
        // This should be handled by the application layer by updating the Pricing entity directly
        // The leadsheet just tracks the pricing relationship
        UpdateTimestamp();
    }

    // Enhanced File Management
    public void AddFile(LeadSheetFile leadSheetFile)
    {
        if (leadSheetFile == null)
            throw new DomainException("Lead sheet file cannot be null");

        _files.Add(leadSheetFile);

        // Auto-set main file if it's the first PDF
        if (leadSheetFile.FileType == FileType.MainPdf)
        {
            AddDomainEvent(new LeadSheetFileUploadedEvent(leadSheetFile.FileId, Id, leadSheetFile.FileType.ToString(),
                leadSheetFile.OriginalFileName ?? "unknown", leadSheetFile.MimeType ?? "application/octet-stream", CreatedBy));
        }

        UpdateTimestamp();
    }

    public void RemoveFile(LeadSheetFile leadSheetFile)
    {
        _files.Remove(leadSheetFile);
        UpdateTimestamp();
    }

    // People Management
    public void AddPerson(LeadSheetPerson leadSheetPerson)
    {
        if (leadSheetPerson == null)
            throw new DomainException("Lead sheet person cannot be null");

        _people.Add(leadSheetPerson);
        UpdateTimestamp();
    }

    public void RemovePerson(LeadSheetPerson leadSheetPerson)
    {
        if (leadSheetPerson == null)
            return;

        if (_people.Remove(leadSheetPerson))
        {
            UpdateTimestamp();
        }
    }

    // Genres Management
    public void AddGenre(LeadSheetGenre leadSheetGenre)
    {
        if (leadSheetGenre == null)
            throw new DomainException("Lead sheet genre cannot be null");

        _genres.Add(leadSheetGenre);
        UpdateTimestamp();
    }

    public void RemoveGenre(LeadSheetGenre leadSheetGenre)
    {
        if (leadSheetGenre == null)
            return;

        if (_genres.Remove(leadSheetGenre))
        {
            UpdateTimestamp();
        }
    }

    // Tags Management
    public void AddTag(LeadSheetTag leadSheetTag)
    {
        if (leadSheetTag == null)
            return;

        if (!_tags.Any(t => t.TagId == leadSheetTag.TagId))
        {
            _tags.Add(leadSheetTag);
            UpdateTimestamp();
        }
    }

    public void RemoveTag(LeadSheetTag leadSheetTag)
    {
        if (leadSheetTag == null)
            return;

        if (_tags.Remove(leadSheetTag))
        {
            UpdateTimestamp();
        }
    }

    public void SetTags(IEnumerable<LeadSheetTag> tags)
    {
        _tags.Clear();
        foreach (var tag in tags.Where(t => t != null))
        {
            _tags.Add(tag);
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
        // Use the new status-based publish method
        TransitionToPublished();
    }

    public void Unpublish(string? reason = null)
    {
        IsPublished = false;
        UpdateTimestamp();
    }

    // Status Management following UserService pattern
    public void TransitionToReady(string? reason = "Files confirmed")
    {
        if (Status != LeadSheetStatus.Draft)
            throw new DomainException($"Cannot transition to Ready from {Status} status");

        if (!HasConfirmedFiles)
            throw new DomainException("Cannot transition to Ready without confirmed files");

        var previousStatus = Status;
        Status = LeadSheetStatus.Ready;

        AddDomainEvent(new LeadSheetStatusChangedEvent(Id, Title, previousStatus, Status, CreatedBy, reason));
        UpdateTimestamp();
    }

    public void TransitionToPublished()
    {
        if (!IsComplete)
            throw new DomainException("Cannot publish incomplete leadsheet");

        if (!HasMainFile)
            throw new DomainException("Cannot publish leadsheet without main PDF file");

        var previousStatus = Status;
        Status = LeadSheetStatus.Published;
        IsPublished = true;

        if (Visibility == Visibility.Draft)
            Visibility = Visibility.Public;

        AddDomainEvent(new LeadSheetStatusChangedEvent(Id, Title, previousStatus, Status, CreatedBy, "Published"));
        AddDomainEvent(new LeadSheetPublishedEvent(Id, Title, Money.Create(Pricing.CurrentPrice, Pricing.Currency?.Code ?? "USD"), CreatedBy, DateTime.UtcNow));
        UpdateTimestamp();
    }

    public void Archive(string? reason = null)
    {
        var previousStatus = Status;
        Status = LeadSheetStatus.Archived;
        IsPublished = false;

        AddDomainEvent(new LeadSheetStatusChangedEvent(Id, Title, previousStatus, Status, CreatedBy, reason ?? "Archived"));
        UpdateTimestamp();
    }

    // Temporary file handling following UserService pattern
    public void AddTemporaryFile(FileType fileType, string objectKey, string? originalFileName = null)
    {
        if (string.IsNullOrWhiteSpace(objectKey))
            throw new DomainException("Object key cannot be null or empty");

        var tempFile = LeadSheetFile.CreateTemporary(Id, fileType, objectKey, originalFileName);
        _files.Add(tempFile);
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

    // Thumbnail Management (for SheetImageService integration)
    public void UpdateThumbnail(Guid fileId, string objectKey, string? url = null)
    {
        if (fileId == Guid.Empty)
            throw new DomainException("ThumbnailFileId cannot be empty");

        if (string.IsNullOrWhiteSpace(objectKey))
            throw new DomainException("ThumbnailObjectKey cannot be null or empty");

        var previousFileId = ThumbnailFileId;
        ThumbnailFileId = fileId;
        ThumbnailObjectKey = objectKey;
        ThumbnailUrl = url;

        AddDomainEvent(new LeadSheetThumbnailUpdatedEvent(
            Id,
            fileId,
            objectKey,
            url,
            previousFileId,
            CreatedBy,
            DateTime.UtcNow));

        UpdateTimestamp();
    }

    public void AddPreviewUrl(string pageKey, string url)
    {
        if (string.IsNullOrWhiteSpace(pageKey))
            throw new DomainException("Preview page key cannot be null or empty");

        if (string.IsNullOrWhiteSpace(url))
            throw new DomainException("Preview URL cannot be null or empty");

        _previewUrls[pageKey] = url;

        AddDomainEvent(new LeadSheetPreviewUrlAddedEvent(
            Id,
            pageKey,
            url,
            CreatedBy,
            DateTime.UtcNow));

        UpdateTimestamp();
    }

    public void ClearPreviewUrls()
    {
        _previewUrls.Clear();
        UpdateTimestamp();
    }

    // Copyright and Legal - These should be handled by updating the Copyright entity directly
    public void SetCopyrightInfo(string? copyrightNotice, string? publisher = null, int? publicationYear = null, bool isPublicDomain = false)
    {
        // This should be handled by the application layer by updating the Copyright entity directly
        // The leadsheet just tracks the copyright relationship
        UpdateTimestamp();
    }

    public void IncrementViewCount()
    {
        // This should be handled by the application layer by updating the Statistics entity directly
        // The leadsheet just tracks the statistics relationship
        UpdateTimestamp();
    }

    public void IncrementDownloadCount()
    {
        // This should be handled by the application layer by updating the Statistics entity directly
        // The leadsheet just tracks the statistics relationship
        UpdateTimestamp();
    }

    public void UpdateRating(decimal averageRating, int ratingCount)
    {
        // This should be handled by the application layer by updating the Statistics entity directly
        // The leadsheet just tracks the statistics relationship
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
    public bool HasMainFile => MainFile != null;
    public bool HasAnyPreview => HasPdfPreview || HasAudioPreview;
    public bool IsComplete => HasMainFile && !string.IsNullOrWhiteSpace(Title) && PrimaryComposer != null;
    public bool CanBePublished => IsComplete && !IsPublished;
    public bool CanBeSold => IsComplete && IsPublished && !IsFree;
    public bool IsDiscoverable => IsPublished && (Visibility == Visibility.Public);

    // Status workflow properties following UserService pattern
    public bool HasConfirmedFiles => _files.Any(f => f.IsConfirmed && f.IsActive);
    public bool HasTemporaryFiles => _files.Any(f => f.IsTemporary && f.IsActive);
    public bool IsReady => Status == LeadSheetStatus.Ready;
    public bool CanTransitionToReady => Status == LeadSheetStatus.Draft && HasConfirmedFiles;
    public bool CanTransitionToPublished => Status == LeadSheetStatus.Ready && IsComplete;
}
