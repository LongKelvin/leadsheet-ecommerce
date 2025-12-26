using System.ComponentModel.DataAnnotations;

namespace UserService.Infrastructure.Configuration;

/// <summary>
/// FileStorageService integration configuration options.
/// </summary>
public sealed class FileStorageServiceOptions
{
    public const string SectionName = "FileStorageService";

    [Required(ErrorMessage = "FileStorageService:BaseUrl is required")]
    [Url]
    public string BaseUrl { get; init; } = default!;

    [Required(ErrorMessage = "FileStorageService:ServiceToken is required")]
    public string ServiceToken { get; init; } = default!;
}
