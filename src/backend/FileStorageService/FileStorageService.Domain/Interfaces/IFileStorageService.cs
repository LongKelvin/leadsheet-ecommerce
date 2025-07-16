using FileStorageService.Domain.ValueObjects;

namespace FileStorageService.Domain.Interfaces;

/// <summary>
/// Abstraction for file storage operations (upload, download, delete, generate URL).
/// </summary>
public interface IFileStorageService
{
    Task<string> UploadFileAsync(FilePath path, Stream content, ContentType contentType, FileSize fileSize, CancellationToken cancellationToken = default);
    Task<Stream> DownloadFileAsync(FilePath path, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(FilePath path, CancellationToken cancellationToken = default);
    Task<string> GenerateSecureUrlAsync(FilePath path, TimeSpan validFor, CancellationToken cancellationToken = default);
}
