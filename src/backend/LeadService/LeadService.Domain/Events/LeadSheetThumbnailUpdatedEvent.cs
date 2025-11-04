namespace LeadService.Domain.Events;

/// <summary>
/// Domain event raised when LeadSheet thumbnail is updated by SheetImageService
/// </summary>
public class LeadSheetThumbnailUpdatedEvent : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public Guid LeadSheetId { get; }
    public Guid ThumbnailFileId { get; }
    public string ThumbnailObjectKey { get; }
    public string? ThumbnailUrl { get; }
    public Guid? PreviousThumbnailFileId { get; }
    public Guid UpdatedBy { get; }
    public DateTime OccurredAt { get; }

    public LeadSheetThumbnailUpdatedEvent(
        Guid leadSheetId,
        Guid thumbnailFileId,
        string thumbnailObjectKey,
        string? thumbnailUrl,
        Guid? previousThumbnailFileId,
        Guid updatedBy,
        DateTime occurredAt)
    {
        LeadSheetId = leadSheetId;
        ThumbnailFileId = thumbnailFileId;
        ThumbnailObjectKey = thumbnailObjectKey;
        ThumbnailUrl = thumbnailUrl;
        PreviousThumbnailFileId = previousThumbnailFileId;
        UpdatedBy = updatedBy;
        OccurredAt = occurredAt;
    }
}
