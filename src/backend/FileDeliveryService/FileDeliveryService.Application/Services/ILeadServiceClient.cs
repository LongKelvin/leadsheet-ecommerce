namespace FileDeliveryService.Application.Services;

/// <summary>
/// Client for fetching lead sheet information from LeadService.
/// </summary>
public interface ILeadServiceClient
{
    /// <summary>
    /// Gets the storage object key for a lead sheet's main file.
    /// </summary>
    Task<LeadSheetFileInfo?> GetLeadSheetFileInfoAsync(Guid leadSheetId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Information about a lead sheet file for delivery.
/// </summary>
public sealed class LeadSheetFileInfo
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? StorageObjectKey { get; init; }
    public string? FileType { get; init; }
}
