using FileStorageService.Domain.ValueObjects;

namespace FileStorageService.Domain.Events;

/// <summary>
/// Domain event raised when a watermarked copy of a file is created.
/// </summary>
public sealed record WatermarkedFileCreatedEvent(
    Guid OriginalFileId,
    ObjectKey OriginalObjectKey,
    Guid WatermarkedFileId,
    ObjectKey WatermarkedObjectKey,
    Guid ForUserId,
    DateTime CreatedAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = CreatedAt;
}

/// <summary>
/// Integration event to notify other services about user avatar updates.
/// </summary>
public sealed record UserAvatarUpdatedEvent(
    Guid UserId,
    ObjectKey NewAvatarKey,
    ObjectKey? PreviousAvatarKey) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

/// <summary>
/// Integration event to notify LeadService about watermarked file generation.
/// </summary>
public sealed record LeadsheetWatermarkedEvent(
    Guid LeadsheetId,
    Guid UserId,
    ObjectKey WatermarkedFileKey) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

/// <summary>
/// Domain event raised when a file expires and should be cleaned up.
/// </summary>
public sealed record FileExpiredEvent(
    ObjectKey ExpiredFileKey,
    EntityReference EntityRef) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
