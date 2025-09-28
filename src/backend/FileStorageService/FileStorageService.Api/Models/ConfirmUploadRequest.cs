using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FileStorageService.Api.Models
{
    /// <summary>
    /// Request model for confirming a successful file upload via pre-signed URL.
    /// </summary>
    public class ConfirmUploadRequest
    {
        /// <summary>
        /// The file ID that was returned when generating the upload URL.
        /// </summary>
        [Required]
        [JsonPropertyName("fileId")]
        public Guid FileId { get; set; }

        /// <summary>
        /// The actual size of the uploaded file in bytes.
        /// </summary>
        [JsonPropertyName("fileSize")]
        public long? FileSize { get; set; }
    }
}