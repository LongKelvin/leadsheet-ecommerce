namespace FileStorageService.Domain.Events;

/// <summary>
/// Raised when a file is uploaded with business context.
/// </summary>
public sealed class FileUploadedEvent(
    Guid fileId,
    string objectKey,
    Guid ownerId,
    DateTime uploadedAt,
    string purpose,
    string entityType,
    Guid entityId,
    long fileSize)
{
    public Guid FileId { get; } = fileId;
    public string ObjectKey { get; } = objectKey;
    public Guid OwnerId { get; } = ownerId;
    public DateTime UploadedAt { get; } = uploadedAt;
    public string Purpose { get; } = purpose;
    public string EntityType { get; } = entityType;
    public Guid EntityId { get; } = entityId;
    public long FileSize { get; } = fileSize;
}
