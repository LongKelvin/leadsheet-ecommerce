using System.Net.Http.Json;
using FileDeliveryService.Application.Services;
using Microsoft.Extensions.Logging;

namespace FileDeliveryService.Infrastructure.HttpClients;

/// <summary>
/// HTTP client for communicating with LeadService.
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

    public async Task<LeadSheetFileInfo?> GetLeadSheetFileInfoAsync(Guid leadSheetId, CancellationToken cancellationToken = default)
    {
        try
        {
            // Call LeadService internal API to get file info
            var response = await _httpClient.GetAsync($"/api/leadsheets/{leadSheetId}/file-info", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Failed to get file info for LeadSheet {LeadSheetId}. Status: {StatusCode}",
                    leadSheetId, response.StatusCode);
                return null;
            }

            var fileInfo = await response.Content.ReadFromJsonAsync<LeadSheetFileInfoResponse>(cancellationToken: cancellationToken);

            if (fileInfo == null)
            {
                _logger.LogWarning("Empty response when getting file info for LeadSheet {LeadSheetId}", leadSheetId);
                return null;
            }

            return new LeadSheetFileInfo
            {
                LeadSheetId = fileInfo.LeadSheetId,
                Title = fileInfo.Title,
                StorageObjectKey = fileInfo.MainFileObjectKey,
                FileType = fileInfo.FileType
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting file info for LeadSheet {LeadSheetId}", leadSheetId);
            return null;
        }
    }

    private sealed class LeadSheetFileInfoResponse
    {
        public Guid LeadSheetId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? MainFileObjectKey { get; set; }
        public string? FileType { get; set; }
    }
}
