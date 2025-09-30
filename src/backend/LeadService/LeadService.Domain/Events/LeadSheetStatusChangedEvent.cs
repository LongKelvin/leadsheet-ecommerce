using LeadService.Domain.Enums;

namespace LeadService.Domain.Events;

/// <summary>
/// Domain event raised when LeadSheet status changes
/// </summary>
public class LeadSheetStatusChangedEvent : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public Guid LeadSheetId { get; }
    public string Title { get; }
    public LeadSheetStatus PreviousStatus { get; }
    public LeadSheetStatus NewStatus { get; }
    public Guid ChangedBy { get; }
    public DateTime OccurredAt { get; }
    public string? ChangeReason { get; }

    public LeadSheetStatusChangedEvent(
        Guid leadSheetId, 
        string title, 
        LeadSheetStatus previousStatus, 
        LeadSheetStatus newStatus, 
        Guid changedBy, 
        string? changeReason = null)
    {
        LeadSheetId = leadSheetId;
        Title = title;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        ChangedBy = changedBy;
        ChangeReason = changeReason;
        OccurredAt = DateTime.UtcNow;
    }
}