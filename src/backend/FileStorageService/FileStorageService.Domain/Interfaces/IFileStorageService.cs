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
}
