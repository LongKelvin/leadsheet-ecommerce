namespace FileStorageService.Domain.Events;

/// <summary>
/// Raised when a file is accessed (e.g., downloaded).
/// </summary>
public sealed class FileAccessedEvent(Guid fileId, Guid userId, DateTime accessedAt)
{
    public Guid FileId { get; } = fileId;
    public Guid UserId { get; } = userId;
    public DateTime AccessedAt { get; } = accessedAt;
}
