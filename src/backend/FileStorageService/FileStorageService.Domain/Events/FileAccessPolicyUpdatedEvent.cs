using FileStorageService.Domain.ValueObjects;

namespace FileStorageService.Domain.Events;

/// <summary>
/// Domain event raised when a file's access policy is updated.
/// </summary>
public sealed record FileAccessPolicyUpdatedEvent(
    Guid FileId,
    ObjectKey ObjectKey,
    AccessPolicy NewPolicy) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
