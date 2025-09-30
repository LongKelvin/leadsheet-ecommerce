using LeadService.Application.DTOs.FileStorage;

namespace LeadService.Application.Interfaces
{
    /// <summary>
    /// HTTP client interface for communicating with FileStorageService.
    /// Provides methods for upload URL generation, file confirmation, and secure downloads.
    /// Critical for Draft workflow integration.
    /// </summary>
    public interface IFileStorageClient
    {
        /// <summary>
        /// Generates a pre-signed upload URL for direct client uploads to MinIO.
        /// Used in Draft workflow when creating leadsheets.
        /// </summary>
        Task<GenerateUploadUrlResponseDto> GenerateUploadUrlAsync(
            GenerateUploadUrlRequestDto request, 
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Confirms that a file has been successfully uploaded via pre-signed URL.
        /// Triggers file completion and event publishing.
        /// </summary>
        Task<FileResponseDto> ConfirmUploadAsync(
            ConfirmUploadRequestDto request, 
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a secure download URL for a file by ID.
        /// Used for providing temporary download links.
        /// </summary>
        Task<SecureUrlResponseDto> GetSecureDownloadUrlAsync(
            Guid fileId, 
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a file from storage.
        /// Used for cleanup when leadsheets are deleted.
        /// </summary>
        Task<bool> DeleteFileAsync(
            Guid fileId, 
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks if the FileStorageService is available.
        /// Used for health checks and resilience patterns.
        /// </summary>
        Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default);
    }
}