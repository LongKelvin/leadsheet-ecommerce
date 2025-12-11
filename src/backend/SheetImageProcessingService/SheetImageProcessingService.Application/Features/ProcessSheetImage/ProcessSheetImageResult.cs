namespace SheetImageProcessingService.Application.Features.ProcessSheetImage;

/// <summary>
/// Result of processing a sheet image.
/// </summary>
public sealed record ProcessSheetImageResult
{
    /// <summary>
    /// Gets a value indicating whether the processing was successful.
    /// </summary>
    public bool IsSuccess { get; init; }

    /// <summary>
    /// Gets the thumbnail object key if successful.
    /// </summary>
    public string? ThumbnailKey { get; init; }

    /// <summary>
    /// Gets all preview page object keys (preview_1.png, preview_2.png, etc.)
    /// </summary>
    public List<string> PreviewKeys { get; init; } = new();

    /// <summary>
    /// Gets the total number of pages in the PDF.
    /// </summary>
    public int TotalPages { get; init; }

    /// <summary>
    /// Gets the error message if processing failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Creates a success result.
    /// </summary>
    public static ProcessSheetImageResult Success(string thumbnailKey, List<string> previewKeys, int totalPages) =>
        new()
        {
            IsSuccess = true,
            ThumbnailKey = thumbnailKey,
            PreviewKeys = previewKeys,
            TotalPages = totalPages
        };

    /// <summary>
    /// Creates a failure result.
    /// </summary>
    public static ProcessSheetImageResult Failure(string errorMessage) =>
        new()
        {
            IsSuccess = false,
            ErrorMessage = errorMessage
        };
}
