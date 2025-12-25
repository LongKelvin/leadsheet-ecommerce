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
    /// Gets the object key for the thumbnail image (1024px max width, aspect ratio preserved).
    /// Stored at: leadsheets/{id}/thumbnail/thumbnail.png
    /// </summary>
    public string ThumbnailKey { get; init; } = string.Empty;

    /// <summary>
    /// Gets all preview page object keys (preview_1.png, preview_2.png, etc.).
    /// Stored at: leadsheets/{id}/previews/preview_N.png
    /// </summary>
    public List<string> PreviewKeys { get; init; } = new();

    /// <summary>
    /// Gets the timestamp when the previews were generated.
    /// </summary>
    public DateTime GeneratedAt { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Gets the total number of pages in the original PDF.
    /// </summary>
    public int TotalPages { get; init; }
}
