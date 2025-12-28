using System.ComponentModel.DataAnnotations;

namespace LeadService.Application.Common;

/// <summary>
/// Storage service options (MinIO/S3)
/// </summary>
public class StorageOptions
{
    public const string SectionName = "Storage";

    [Required(ErrorMessage = "Storage:Provider is required")]
    public string Provider { get; init; } = "MinIO";

    [Required(ErrorMessage = "Storage:BucketName is required")]
    public string BucketName { get; init; } = default!;

    [Required(ErrorMessage = "Storage:PublicEndpoint is required")]
    [Url]
    public string PublicEndpoint { get; init; } = default!;
}
