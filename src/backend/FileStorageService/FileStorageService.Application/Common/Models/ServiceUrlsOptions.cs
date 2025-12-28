namespace FileStorageService.Application.Common.Models;

/// <summary>
/// Options for service URLs used by Application layer handlers
/// </summary>
public class ServiceUrlsOptions
{
    public const string SectionName = "ServiceUrls";

    /// <summary>
    /// Base URL for the API Gateway (e.g., http://localhost:5041)
    /// </summary>
    public string ApiGateway { get; init; } = "http://localhost:5041";
}
