using Microsoft.Extensions.Logging;
using FileStorageService.Application.Interfaces;

namespace FileStorageService.Infrastructure.ExternalServices;

/// <summary>
/// Implementation of ILeadSheetServiceClient for communicating with LeadService via API Gateway.
/// </summary>
public class LeadSheetServiceClient : ILeadSheetServiceClient
{
    private readonly ILogger<LeadSheetServiceClient> _logger;
    private readonly HttpClient _httpClient;

    public LeadSheetServiceClient(ILogger<LeadSheetServiceClient> logger, HttpClient httpClient)
    {
        _logger = logger;
        _httpClient = httpClient;
    }

    // TODO: Implement methods for lead sheet association, validation, etc.
    // For now, this is a placeholder implementation
}
