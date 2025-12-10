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
    /// Gets the preview page 1 object key if successful.
    /// </summary>
    public string? Preview1Key { get; init; }

    /// <summary>
    /// Gets the preview page 2 object key if successful.
    /// </summary>
    public string? Preview2Key { get; init; }

    /// <summary>
    /// Gets the preview page 3 object key if successful.
    /// </summary>
    public string? Preview3Key { get; init; }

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
    public static ProcessSheetImageResult Success(string thumbnailKey, string preview1Key, string? preview2Key, string? preview3Key, int totalPages) =>
        new()
        {
            IsSuccess = true,
            ThumbnailKey = thumbnailKey,
            Preview1Key = preview1Key,
            Preview2Key = preview2Key,
            Preview3Key = preview3Key,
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
