using System.ComponentModel.DataAnnotations;

namespace LeadService.Infrastructure.Configuration;

/// <summary>
/// FileStorageService HTTP client options
/// </summary>
public class FileStorageServiceOptions
{
    public const string SectionName = "FileStorageService";

    [Required(ErrorMessage = "FileStorageService:BaseUrl is required")]
    [Url]
    public string BaseUrl { get; init; } = default!;

    [Required(ErrorMessage = "FileStorageService:ServiceToken is required")]
    public string ServiceToken { get; init; } = default!;
}
