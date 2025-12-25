using LeadService.Domain.Enums;

namespace LeadService.Application.DTOs;

public class LeadSheetDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    // Reference data with IDs and names for frontend consumption
    public Guid? ComposerId { get; set; }
    public string? ComposerName { get; set; }
    public Guid? ArrangerId { get; set; }
    public string? ArrangerName { get; set; }
    public Guid? LyricistId { get; set; }
    public string? LyricistName { get; set; }
    public Guid? GenreId { get; set; }
    public string? GenreName { get; set; }
    public Guid? MusicalKeyId { get; set; }
    public string? MusicalKeyName { get; set; }
    public int? Tempo { get; set; }
    public string? TimeSignature { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public int? DurationSeconds { get; set; }
    public string? Description { get; set; }
    public string? ChordProgression { get; set; }
    public string? Form { get; set; }

    // File references
    public FileReferenceDto? MainFile { get; set; }
    public FileReferenceDto? AudioPreview { get; set; }
    public FileReferenceDto? Thumbnail { get; set; }
    public Dictionary<string, string>? PdfPreviewUrls { get; set; }

    // File URLs (for API compatibility)
    public string? MainFileUrl { get; set; }
    public string? AudioPreviewUrl { get; set; }
    public string? ThumbnailUrl { get; set; }

    // Status tracking
    public LeadSheetStatus Status { get; set; }

    // Business properties
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD"; // Keep for backward compatibility
    public CurrencyDto? CurrencyInfo { get; set; } // New detailed currency information
    public bool IsPublished { get; set; }
    public bool IsFree { get; set; }
    public LicenseType LicenseType { get; set; }

    // Metadata
    public Guid CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int Version { get; set; }

    // Statistics
    public int DownloadCount { get; set; }
    public int ViewCount { get; set; }
    public decimal AverageRating { get; set; }
    public int RatingCount { get; set; }
}

public class FileReferenceDto
{
    public Guid FileId { get; set; }
    public string ObjectKey { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? ContentType { get; set; }
    public long? FileSize { get; set; }
    public string? DisplaySize { get; set; }
}