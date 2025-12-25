using System.Text.Json.Serialization;
using FileStorageService.Application.DTOs;

namespace FileStorageService.Api.Models;

/// <summary>
/// Response model for file replacement operation
/// </summary>
public class ReplaceFileResponse
{
    /// <summary>
    /// The ID of the new file that will replace the existing one
    /// </summary>
    [JsonPropertyName("newFileId")]
    public string NewFileId { get; set; } = string.Empty;

    /// <summary>
    /// The presigned URL where the new file should be uploaded
    /// </summary>
    [JsonPropertyName("uploadUrl")]
    public string UploadUrl { get; set; } = string.Empty;

    /// <summary>
    /// The object key for the new file in storage
    /// </summary>
    [JsonPropertyName("objectKey")]
    public string ObjectKey { get; set; } = string.Empty;

    /// <summary>
    /// When the upload URL expires
    /// </summary>
    [JsonPropertyName("expiresAt")]
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// URL to call after successful upload to confirm the replacement
    /// </summary>
    [JsonPropertyName("confirmUploadUrl")]
    public string ConfirmUploadUrl { get; set; } = string.Empty;

    /// <summary>
    /// Instructions for completing the file replacement
    /// </summary>
    [JsonPropertyName("instructions")]
    public string Instructions { get; set; } = string.Empty;

    /// <summary>
    /// Convert from DTO
    /// </summary>
    public static ReplaceFileResponse FromDto(ReplaceFileResponseDto dto)
    {
        return new ReplaceFileResponse
        {
            NewFileId = dto.NewFileId,
            UploadUrl = dto.UploadUrl,
            ObjectKey = dto.ObjectKey,
            ExpiresAt = dto.ExpiresAt,
            ConfirmUploadUrl = dto.ConfirmUploadUrl,
            Instructions = dto.Instructions
        };
    }
}