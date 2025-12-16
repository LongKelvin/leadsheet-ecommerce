namespace Shared.Storage.Configuration;

/// <summary>
/// Configuration options for MinIO storage provider.
/// </summary>
public class MinioOptions
{
    /// <summary>
    /// The MinIO server endpoint (e.g., "localhost:9000" or "minio.example.com").
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// The access key for authentication.
    /// </summary>
    public string AccessKey { get; set; } = string.Empty;

    /// <summary>
    /// The secret key for authentication.
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Whether to use SSL/TLS for connections. Default is true.
    /// </summary>
    public bool UseSsl { get; set; } = true;

    /// <summary>
    /// The region for the MinIO server. Optional.
    /// </summary>
    public string? Region { get; set; }

    /// <summary>
    /// Validates the configuration options.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when required configuration is missing</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Endpoint))
        {
            throw new InvalidOperationException("MinIO Endpoint is required but not configured.");
        }

        if (string.IsNullOrWhiteSpace(AccessKey))
        {
            throw new InvalidOperationException("MinIO AccessKey is required but not configured.");
        }

        if (string.IsNullOrWhiteSpace(SecretKey))
        {
            throw new InvalidOperationException("MinIO SecretKey is required but not configured.");
        }
    }
}
