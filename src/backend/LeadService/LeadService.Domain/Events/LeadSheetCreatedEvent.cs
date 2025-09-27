namespace LeadService.Domain.Events;

public record LeadSheetCreatedEvent(
    Guid LeadSheetId,
    string Title,
    string Composer,
    Guid CreatedBy,
    DateTime CreatedAt) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}