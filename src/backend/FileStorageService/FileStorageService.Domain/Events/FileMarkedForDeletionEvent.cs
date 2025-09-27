using FileStorageService.Domain.ValueObjects;

namespace FileStorageService.Domain.Events;

/// <summary>
/// Domain event raised when a file is marked for deletion.
/// </summary>
public sealed record FileMarkedForDeletionEvent(
    Guid FileId,
    ObjectKey ObjectKey,
    EntityReference EntityRef,
    Guid DeletedBy,
    DateTime MarkedAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = MarkedAt;
}
