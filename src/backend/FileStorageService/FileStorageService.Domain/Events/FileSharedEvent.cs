namespace FileStorageService.Domain.Events;

/// <summary>
/// Raised when a file is shared with another user.
/// </summary>
public sealed class FileSharedEvent(
    Guid fileId,
    Guid sharerUserId,
    Guid recipientUserId,
    DateTime sharedAt,
    DateTime? expiration = null)
{
    public Guid FileId { get; } = fileId;
    public Guid SharerUserId { get; } = sharerUserId;
    public Guid RecipientUserId { get; } = recipientUserId;
    public DateTime SharedAt { get; } = sharedAt;
    public DateTime? Expiration { get; } = expiration;
}
