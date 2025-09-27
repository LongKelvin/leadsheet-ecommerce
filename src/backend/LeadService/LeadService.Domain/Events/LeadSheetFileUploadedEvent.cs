using LeadService.Domain.ValueObjects;

namespace LeadService.Domain.Events;

public record LeadSheetFileUploadedEvent(
    Guid LeadSheetId,
    FileReference FileReference,
    string FileType, // "main", "audio", "thumbnail"
    Guid UploadedBy,
    DateTime UploadedAt) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}