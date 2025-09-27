namespace FileStorageService.Domain.Events;

/// <summary>
/// Raised when file meta-data or content is updated (e.g., versioning).
/// </summary>
public sealed class FileUpdatedEvent(
    Guid fileId,
    string updatedBy,
    DateTime updatedAt,
    string? details = null)
{
    public Guid FileId { get; } = fileId;
    public string UpdatedBy { get; } = updatedBy;
    public DateTime UpdatedAt { get; } = updatedAt;
    public string? Details { get; } = details;
}
