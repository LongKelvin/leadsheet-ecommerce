using LeadService.Domain.ValueObjects;

namespace LeadService.Domain.Events;

public record LeadSheetPublishedEvent(
    Guid LeadSheetId,
    string Title,
    Money Price,
    Guid PublishedBy,
    DateTime PublishedAt) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}