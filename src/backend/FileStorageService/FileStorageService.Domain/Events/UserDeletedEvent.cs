namespace FileStorageService.Domain.Events;

/// <summary>
/// Raised when a user is deleted (for cascading file cleanup).
/// </summary>
public sealed class UserDeletedEvent
{
    public Guid UserId { get; }
    public DateTime DeletedAt { get; }
    public UserDeletedEvent(Guid userId, DateTime deletedAt)
    {
        UserId = userId;
        DeletedAt = deletedAt;
    }
}
