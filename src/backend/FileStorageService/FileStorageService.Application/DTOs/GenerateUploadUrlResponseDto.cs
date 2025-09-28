namespace FileStorageService.Application.DTOs
{
    /// <summary>
    /// Response DTO for pre-signed upload URL generation.
    /// Returns the upload URL and associated metadata.
    /// </summary>
    public class GenerateUploadUrlResponseDto
    {
        /// <summary>
        /// The pre-signed upload URL for direct client upload to MinIO.
        /// </summary>
        public string UploadUrl { get; set; } = string.Empty;

        /// <summary>
        /// The unique file ID that will be assigned to this upload.
        /// </summary>
        public Guid FileId { get; set; }

        /// <summary>
        /// The object key path in storage where the file will be stored.
        /// </summary>
        public string ObjectKey { get; set; } = string.Empty;

        /// <summary>
        /// When the upload URL expires.
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// The file name as it will be stored.
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Instructions for the client on how to use the upload URL.
        /// </summary>
        public string Instructions { get; set; } = "Use PUT request to upload file directly to the uploadUrl. After successful upload, call /api/files/confirm-upload to complete the process.";
    }
}