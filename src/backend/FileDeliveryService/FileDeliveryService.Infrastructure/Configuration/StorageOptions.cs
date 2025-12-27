using System.ComponentModel.DataAnnotations;

namespace FileDeliveryService.Infrastructure.Configuration;

/// <summary>
/// MinIO storage configuration options.
/// Binds to "Storage" section in configuration.
/// </summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// MinIO server endpoint (host:port).
    /// </summary>
    [Required(ErrorMessage = "Storage Endpoint is required")]
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// MinIO access key for authentication.
    /// </summary>
    [Required(ErrorMessage = "Storage AccessKey is required")]
    public string AccessKey { get; set; } = string.Empty;

    /// <summary>
    /// MinIO secret key for authentication.
    /// </summary>
    [Required(ErrorMessage = "Storage SecretKey is required")]
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Default bucket name for file storage.
    /// </summary>
    [Required(ErrorMessage = "Storage Bucket is required")]
    public string Bucket { get; set; } = string.Empty;

    /// <summary>
    /// Whether to use SSL for MinIO connections.
    /// </summary>
    public bool UseSSL { get; set; } = false;
}
