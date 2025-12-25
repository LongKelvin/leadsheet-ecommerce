namespace LeadService.Application.DTOs.FileStorage
{
    /// <summary>
    /// Request DTO for generating pre-signed upload URLs from FileStorageService.
    /// Maps to FileStorageService's GenerateUploadUrlRequest.
    /// </summary>
    public class GenerateUploadUrlRequestDto
    {
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public Guid EntityId { get; set; }
        public long? FileSize { get; set; }
        public string? Metadata { get; set; }
    }

    /// <summary>
    /// Response DTO for pre-signed upload URL generation from FileStorageService.
    /// Maps to FileStorageService's GenerateUploadUrlResponse.
    /// </summary>
    public class GenerateUploadUrlResponseDto
    {
        public string UploadUrl { get; set; } = string.Empty;
        public Guid FileId { get; set; }
        public string ObjectKey { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string Instructions { get; set; } = string.Empty;
    }

    /// <summary>
    /// Request DTO for confirming successful file uploads.
    /// </summary>
    public class ConfirmUploadRequestDto
    {
        public Guid FileId { get; set; }
        public long? FileSize { get; set; }
    }

    /// <summary>
    /// Response DTO for file operations from FileStorageService.
    /// </summary>
    public class FileResponseDto
    {
        public Guid FileId { get; set; }
        public string ObjectKey { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public long Size { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public bool IsPublic { get; set; }
    }

    /// <summary>
    /// Response DTO for secure download URLs from FileStorageService.
    /// </summary>
    public class SecureUrlResponseDto
    {
        public string Url { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }
}