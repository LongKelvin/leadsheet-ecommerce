using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using OrderService.Application.Services;

namespace OrderService.Infrastructure.Services;

/// <summary>
/// HTTP client for LeadService integration.
/// </summary>
public sealed class LeadServiceClient : ILeadServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LeadServiceClient> _logger;

    public LeadServiceClient(HttpClient httpClient, ILogger<LeadServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<LeadSheetInfo?> GetLeadSheetInfoAsync(Guid leadSheetId, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Fetching leadsheet info for {LeadSheetId}", leadSheetId);

            var response = await _httpClient.GetAsync($"/api/leadsheets/{leadSheetId}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Failed to fetch leadsheet {LeadSheetId}: {StatusCode}",
                    leadSheetId, response.StatusCode);
                return null;
            }

            var leadsheet = await response.Content.ReadFromJsonAsync<LeadSheetDto>(cancellationToken);

            if (leadsheet == null)
            {
                return null;
            }

            return new LeadSheetInfo
            {
                Id = leadsheet.Id,
                Title = leadsheet.Title,
                Composer = leadsheet.Composer
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching leadsheet info for {LeadSheetId}", leadSheetId);
            return null;
        }
    }

    private sealed class LeadSheetDto
    {
        public Guid Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Composer { get; init; } = string.Empty;
    }
}
