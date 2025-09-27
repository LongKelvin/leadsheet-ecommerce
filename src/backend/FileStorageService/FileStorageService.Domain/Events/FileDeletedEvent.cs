namespace FileStorageService.Domain.Events;

/// <summary>
/// Raised when a file is deleted.
/// </summary>
public sealed class FileDeletedEvent(Guid fileId, Guid ownerId, DateTime deletedAt)
{
    public Guid FileId { get; } = fileId;
    public Guid OwnerId { get; } = ownerId;
    public DateTime DeletedAt { get; } = deletedAt;
}
