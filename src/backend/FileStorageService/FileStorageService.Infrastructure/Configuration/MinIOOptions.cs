using System.ComponentModel.DataAnnotations;

namespace FileStorageService.Infrastructure.Configuration;

/// <summary>
/// MinIO storage configuration options
/// </summary>
public class MinIOOptions
{
    public const string SectionName = "Storage";

    [Required(ErrorMessage = "Storage:Endpoint is required")]
    public string Endpoint { get; init; } = default!;

    [Required(ErrorMessage = "Storage:AccessKey is required")]
    public string AccessKey { get; init; } = default!;

    [Required(ErrorMessage = "Storage:SecretKey is required")]
    public string SecretKey { get; init; } = default!;

    [Required(ErrorMessage = "Storage:Bucket is required")]
    public string Bucket { get; init; } = default!;
}
