using System.Text.Json.Serialization;
using FileStorageService.Application.DTOs;

namespace FileStorageService.Api.Models
{
    /// <summary>
    /// API response model for pre-signed upload URL generation.
    /// Extends the DTO with JSON serialization attributes for API responses.
    /// </summary>
    public class GenerateUploadUrlResponse : GenerateUploadUrlResponseDto
    {
        /// <summary>
        /// The pre-signed upload URL for direct client upload to MinIO.
        /// </summary>
        [JsonPropertyName("uploadUrl")]
        public new string UploadUrl { get; set; } = string.Empty;

        /// <summary>
        /// The unique file ID that will be assigned to this upload.
        /// </summary>
        [JsonPropertyName("fileId")]
        public new Guid FileId { get; set; }

        /// <summary>
        /// The object key path in storage where the file will be stored.
        /// </summary>
        [JsonPropertyName("objectKey")]
        public new string ObjectKey { get; set; } = string.Empty;

        /// <summary>
        /// When the upload URL expires.
        /// </summary>
        [JsonPropertyName("expiresAt")]
        public new DateTime ExpiresAt { get; set; }

        /// <summary>
        /// The file name as it will be stored.
        /// </summary>
        [JsonPropertyName("fileName")]
        public new string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Instructions for the client on how to use the upload URL.
        /// </summary>
        [JsonPropertyName("instructions")]
        public new string Instructions { get; set; } = "Use PUT request to upload file directly to the uploadUrl. After successful upload, call /api/files/confirm-upload to complete the process.";

        /// <summary>
        /// Convert from DTO to API response model.
        /// </summary>
        public static GenerateUploadUrlResponse FromDto(GenerateUploadUrlResponseDto dto)
        {
            return new GenerateUploadUrlResponse
            {
                UploadUrl = dto.UploadUrl,
                FileId = dto.FileId,
                ObjectKey = dto.ObjectKey,
                ExpiresAt = dto.ExpiresAt,
                FileName = dto.FileName,
                Instructions = dto.Instructions
            };
        }
    }
}