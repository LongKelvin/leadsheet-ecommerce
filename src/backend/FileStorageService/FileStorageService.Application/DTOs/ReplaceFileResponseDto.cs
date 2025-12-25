namespace FileStorageService.Application.DTOs;

/// <summary>
/// Response DTO for file replacement operation
/// </summary>
public class ReplaceFileResponseDto
{
    public string NewFileId { get; set; } = string.Empty;
    public string UploadUrl { get; set; } = string.Empty;
    public string ObjectKey { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string ConfirmUploadUrl { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
}