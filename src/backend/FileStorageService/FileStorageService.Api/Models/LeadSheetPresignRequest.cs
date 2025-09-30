using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FileStorageService.Api.Models
{
    /// <summary>
    /// LeadSheet-specific presign URL request following microservices workflow.
    /// This endpoint is called after creating a Draft LeadSheet to get upload URLs.
    /// </summary>
    public class LeadSheetPresignRequest
    {
        /// <summary>
        /// The LeadSheet ID that was created in Draft status.
        /// </summary>
        [Required]
        [JsonPropertyName("leadSheetId")]
        public Guid LeadSheetId { get; set; }

        /// <summary>
        /// The file type to upload ("main", "audio", "thumbnail").
        /// </summary>
        [Required]
        [JsonPropertyName("fileType")]
        public string FileType { get; set; } = string.Empty;

        /// <summary>
        /// Optional custom filename (defaults to leadsheet.pdf, audio.mp3, etc.).
        /// </summary>
        [JsonPropertyName("fileName")]
        public string? FileName { get; set; }

        /// <summary>
        /// Optional content type (defaults based on fileType).
        /// </summary>
        [JsonPropertyName("contentType")]
        public string? ContentType { get; set; }

        /// <summary>
        /// Optional file size hint for validation (in bytes).
        /// </summary>
        [JsonPropertyName("fileSize")]
        public long? FileSize { get; set; }
    }
}