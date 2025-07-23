using FileStorageService.Domain.ValueObjects;

namespace FileStorageService.Domain.Events;

/// <summary>
/// Domain event raised when a file is successfully stored.
/// </summary>
public sealed record FileStoredEvent(
    Guid FileId,
    ObjectKey ObjectKey,
    EntityReference EntityRef,
    FilePurpose Purpose,
    DateTime StoredAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = StoredAt;
}
