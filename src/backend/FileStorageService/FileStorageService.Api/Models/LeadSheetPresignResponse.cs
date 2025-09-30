using System.Text.Json.Serialization;

namespace FileStorageService.Api.Models
{
    /// <summary>
    /// LeadSheet-specific presign URL response with enhanced workflow guidance.
    /// </summary>
    public class LeadSheetPresignResponse
    {
        /// <summary>
        /// The pre-signed upload URL for direct client upload to MinIO.
        /// </summary>
        [JsonPropertyName("uploadUrl")]
        public string UploadUrl { get; set; } = string.Empty;

        /// <summary>
        /// The unique file ID that will be assigned to this upload.
        /// </summary>
        [JsonPropertyName("fileId")]
        public Guid FileId { get; set; }

        /// <summary>
        /// The object key path in MinIO storage.
        /// </summary>
        [JsonPropertyName("objectKey")]
        public string ObjectKey { get; set; } = string.Empty;

        /// <summary>
        /// When the upload URL expires.
        /// </summary>
        [JsonPropertyName("expiresAt")]
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// The LeadSheet ID this upload is associated with.
        /// </summary>
        [JsonPropertyName("leadSheetId")]
        public Guid LeadSheetId { get; set; }

        /// <summary>
        /// The file type being uploaded ("main", "audio", "thumbnail").
        /// </summary>
        [JsonPropertyName("fileType")]
        public string FileType { get; set; } = string.Empty;

        /// <summary>
        /// The file name as it will be stored.
        /// </summary>
        [JsonPropertyName("fileName")]
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Instructions for completing the upload workflow.
        /// </summary>
        [JsonPropertyName("instructions")]
        public string Instructions { get; set; } = "1. PUT file to uploadUrl, 2. Call /api/files/confirm-upload with fileId, 3. LeadSheet will auto-transition from Draft to Ready status";

        /// <summary>
        /// URL to confirm the upload after successful file upload.
        /// </summary>
        [JsonPropertyName("confirmUploadUrl")]
        public string ConfirmUploadUrl { get; set; } = "/api/files/confirm-upload";
    }
}