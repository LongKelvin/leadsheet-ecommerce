namespace FileStorageService.Application.Features.Files.ConfirmReplacement;

public class ConfirmReplacementResponseDto
{
    public Guid NewFileId { get; set; }
    public Guid OldFileId { get; set; }
    public string NewObjectKey { get; set; } = string.Empty;
    public string OldObjectKey { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CompletedAt { get; set; }
}