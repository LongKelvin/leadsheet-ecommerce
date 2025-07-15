namespace FileStorageService.Domain.Events;

/// <summary>
/// Raised when a file is uploaded.
/// </summary>
public sealed class FileUploadedEvent(
    Guid fileId,
    string path,
    Guid ownerId,
    DateTime uploadedAt)
{
    public Guid FileId { get; } = fileId;
    public string Path { get; } = path;
    public Guid OwnerId { get; } = ownerId;
    public DateTime UploadedAt { get; } = uploadedAt;
}
