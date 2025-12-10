namespace SheetImageProcessingService.Domain.Events;

/// <summary>
/// Domain event raised when lead sheet preview images have been successfully generated.
/// </summary>
public sealed record LeadSheetPreviewGeneratedEvent
{
    /// <summary>
    /// Gets the lead sheet identifier.
    /// </summary>
    public Guid LeadSheetId { get; init; }

    /// <summary>
    /// Gets the object key for the thumbnail image (300x400).
    /// </summary>
    public string ThumbnailKey { get; init; } = string.Empty;

    /// <summary>
    /// Gets the object key for preview page 1.
    /// </summary>
    public string Preview1Key { get; init; } = string.Empty;

    /// <summary>
    /// Gets the object key for preview page 2.
    /// </summary>
    public string? Preview2Key { get; init; }

    /// <summary>
    /// Gets the object key for preview page 3.
    /// </summary>
    public string? Preview3Key { get; init; }

    /// <summary>
    /// Gets the timestamp when the previews were generated.
    /// </summary>
    public DateTime GeneratedAt { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Gets the total number of pages in the original PDF.
    /// </summary>
    public int TotalPages { get; init; }
}
