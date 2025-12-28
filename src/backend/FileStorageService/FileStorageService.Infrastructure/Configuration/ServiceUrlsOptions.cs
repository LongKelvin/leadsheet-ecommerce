using System.ComponentModel.DataAnnotations;

namespace FileStorageService.Infrastructure.Configuration;

/// <summary>
/// Options for service URLs used across the application
/// </summary>
public class ServiceUrlsOptions
{
    public const string SectionName = "ServiceUrls";

    /// <summary>
    /// Base URL for the API Gateway (e.g., http://localhost:5041)
    /// </summary>
    public string ApiGateway { get; init; } = "http://localhost:5041";

    /// <summary>
    /// OIDC Authority URL for token validation
    /// </summary>
    public string OidcAuthority { get; init; } = "http://localhost:5134";

    /// <summary>
    /// Port number for FileStorageService
    /// </summary>
    [Range(1, 65535, ErrorMessage = "ServiceUrls:FileStoragePort must be between 1 and 65535")]
    public int FileStoragePort { get; init; } = 5240;
}
