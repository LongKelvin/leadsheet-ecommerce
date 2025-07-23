using FileStorageService.Domain.ValueObjects;

namespace FileStorageService.Domain.Events;

/// <summary>
/// Domain event raised when a file is replaced by a new version.
/// </summary>
public sealed record FileReplacedEvent(
    Guid OriginalFileId,
    ObjectKey OriginalObjectKey,
    Guid ReplacedById,
    DateTime ReplacedAt) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = ReplacedAt;
}
