using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FileStorageService.Api.Models
{
    /// <summary>
    /// Request model for generating pre-signed upload URLs.
    /// Used by LeadService to get upload URLs for Draft workflow.
    /// </summary>
    public class GenerateUploadUrlRequest
    {
        /// <summary>
        /// The name of the file to be uploaded.
        /// </summary>
        [Required]
        [JsonPropertyName("fileName")]
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// The content type of the file (e.g., "application/pdf", "audio/mpeg").
        /// </summary>
        [Required]
        [JsonPropertyName("contentType")]
        public string ContentType { get; set; } = string.Empty;

        /// <summary>
        /// The business purpose of the file (e.g., "main", "audio", "thumbnail").
        /// </summary>
        [Required]
        [JsonPropertyName("purpose")]
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// The type of entity this file belongs to (e.g., "leadsheet", "user").
        /// </summary>
        [Required]
        [JsonPropertyName("entityType")]
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// The ID of the entity this file belongs to.
        /// </summary>
        [Required]
        [JsonPropertyName("entityId")]
        public Guid EntityId { get; set; }

        /// <summary>
        /// Optional file size hint for validation (in bytes).
        /// </summary>
        [JsonPropertyName("fileSize")]
        public long? FileSize { get; set; }

        /// <summary>
        /// Optional metadata for the file upload.
        /// </summary>
        [JsonPropertyName("metadata")]
        public string? Metadata { get; set; }

        /// <summary>
        /// Optional ID of an existing file to replace. When provided, the old file will be deleted after successful upload.
        /// </summary>
        [JsonPropertyName("replaceFileId")]
        public string? ReplaceFileId { get; set; }
    }
}