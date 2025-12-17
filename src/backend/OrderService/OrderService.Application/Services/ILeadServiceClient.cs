namespace OrderService.Application.Services;

/// <summary>
/// Client for fetching leadsheet information from LeadService.
/// </summary>
public interface ILeadServiceClient
{
    Task<LeadSheetInfo?> GetLeadSheetInfoAsync(Guid leadSheetId, CancellationToken cancellationToken = default);
}

/// <summary>
/// LeadSheet information DTO.
/// </summary>
public sealed class LeadSheetInfo
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Composer { get; init; } = string.Empty;
}
