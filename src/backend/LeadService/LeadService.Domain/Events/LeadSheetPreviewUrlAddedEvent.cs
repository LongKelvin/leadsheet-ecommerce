namespace LeadService.Domain.Events;

/// <summary>
/// Domain event raised when a preview URL is added to a LeadSheet by SheetImageService
/// </summary>
public class LeadSheetPreviewUrlAddedEvent : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public Guid LeadSheetId { get; }
    public string PageKey { get; }
    public string PreviewUrl { get; }
    public Guid AddedBy { get; }
    public DateTime OccurredAt { get; }

    public LeadSheetPreviewUrlAddedEvent(
        Guid leadSheetId,
        string pageKey,
        string previewUrl,
        Guid addedBy,
        DateTime occurredAt)
    {
        LeadSheetId = leadSheetId;
        PageKey = pageKey;
        PreviewUrl = previewUrl;
        AddedBy = addedBy;
        OccurredAt = occurredAt;
    }
}
