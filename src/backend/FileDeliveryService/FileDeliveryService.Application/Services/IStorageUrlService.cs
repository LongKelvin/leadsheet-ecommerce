namespace FileDeliveryService.Application.Services;

/// <summary>
/// Service for generating secure download URLs.
/// </summary>
public interface IStorageUrlService
{
    /// <summary>
    /// Generates a short-lived presigned URL for download redirect.
    /// </summary>
    Task<string> GeneratePresignedDownloadUrlAsync(string objectKey, TimeSpan validFor, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a file exists in storage.
    /// </summary>
    Task<bool> FileExistsAsync(string objectKey, CancellationToken cancellationToken = default);
}
