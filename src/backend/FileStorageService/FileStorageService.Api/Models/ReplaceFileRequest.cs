using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FileStorageService.Api.Models;

/// <summary>
/// Request model for replacing an existing file with a new one
/// </summary>
public class ReplaceFileRequest
{
    /// <summary>
    /// The ID of the existing file to replace
    /// </summary>
    [Required]
    [JsonPropertyName("existingFileId")]
    public string ExistingFileId { get; set; } = string.Empty;

    /// <summary>
    /// The name of the new file to upload
    /// </summary>
    [Required]
    [JsonPropertyName("newFileName")]
    public string NewFileName { get; set; } = string.Empty;

    /// <summary>
    /// The content type of the new file (e.g., "application/pdf")
    /// </summary>
    [Required]
    [JsonPropertyName("contentType")]
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// The size of the new file in bytes
    /// </summary>
    [Required]
    [JsonPropertyName("fileSize")]
    public long FileSize { get; set; }

    /// <summary>
    /// Optional metadata for the new file
    /// </summary>
    [JsonPropertyName("metadata")]
    public string? Metadata { get; set; }
}