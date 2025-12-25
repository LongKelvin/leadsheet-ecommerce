using FileStorageService.Domain.ValueObjects;

namespace FileStorageService.Domain.Interfaces;

/// <summary>
/// Abstraction for file storage operations (upload, download, delete, generate URL).
/// </summary>
public interface IFileStorageService
{
    Task<string> UploadFileAsync(ObjectKey objectKey, Stream content, ContentType contentType, FileSize fileSize, CancellationToken cancellationToken = default);
    Task<Stream> DownloadFileAsync(ObjectKey objectKey, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(ObjectKey objectKey, CancellationToken cancellationToken = default);
    Task<string> GenerateSecureUrlAsync(ObjectKey objectKey, TimeSpan validFor, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Generates a pre-signed upload URL for direct client uploads to storage.
    /// Critical for Draft workflow where LeadService needs upload URLs for frontend.
    /// </summary>
    Task<string> GenerateUploadUrlAsync(ObjectKey objectKey, ContentType contentType, TimeSpan validFor, CancellationToken cancellationToken = default);

    Task<bool> FileExistsAsync(ObjectKey objectKey, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets the public URL for a file that can be accessed without authentication.
    /// For MinIO: Returns public bucket URL or presigned URL with 7-day expiry.
    /// For CDN: Would return CDN URL.
    /// Used to populate publicUrl field in FileUploadedIntegrationEvent for frontend caching.
    /// </summary>
    Task<string> GetPublicUrlAsync(ObjectKey objectKey, CancellationToken cancellationToken = default);
}
