using System.ComponentModel.DataAnnotations;

namespace SheetImageProcessingService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for object storage (MinIO/S3).
/// Secrets are loaded from user-secrets in Development or environment variables in Production.
/// </summary>
public class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Storage provider type: "Minio" or "AzureBlob"
    /// </summary>
    [Required(ErrorMessage = "Storage:Provider is required")]
    public string Provider { get; init; } = "Minio";

    /// <summary>
    /// MinIO/S3 storage configuration.
    /// </summary>
    public MinioStorageOptions Minio { get; init; } = new();
}

/// <summary>
/// MinIO-specific storage configuration.
/// </summary>
public class MinioStorageOptions
{
    /// <summary>
    /// MinIO server endpoint (e.g., localhost:9000).
    /// </summary>
    [Required(ErrorMessage = "Storage:Minio:Endpoint is required")]
    public string Endpoint { get; init; } = default!;

    /// <summary>
    /// MinIO access key (username).
    /// </summary>
    [Required(ErrorMessage = "Storage:Minio:AccessKey is required")]
    public string AccessKey { get; init; } = default!;

    /// <summary>
    /// MinIO secret key (password).
    /// </summary>
    [Required(ErrorMessage = "Storage:Minio:SecretKey is required")]
    public string SecretKey { get; init; } = default!;

    /// <summary>
    /// Whether to use SSL/TLS for connections.
    /// </summary>
    public bool UseSsl { get; init; } = false;

    /// <summary>
    /// AWS region for S3-compatible APIs.
    /// </summary>
    public string Region { get; init; } = "us-east-1";
}
