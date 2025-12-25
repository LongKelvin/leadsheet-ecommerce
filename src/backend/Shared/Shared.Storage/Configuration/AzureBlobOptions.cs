namespace Shared.Storage.Configuration;

/// <summary>
/// Configuration options for Azure Blob Storage provider.
/// </summary>
public class AzureBlobOptions
{
    /// <summary>
    /// The connection string for Azure Blob Storage.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// The storage account name. Optional, can be extracted from connection string.
    /// </summary>
    public string? AccountName { get; set; }

    /// <summary>
    /// The storage account key. Optional, can be extracted from connection string.
    /// </summary>
    public string? AccountKey { get; set; }

    /// <summary>
    /// The blob service endpoint URL. Optional.
    /// </summary>
    public string? ServiceUrl { get; set; }

    /// <summary>
    /// Validates the configuration options.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when required configuration is missing</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString) && string.IsNullOrWhiteSpace(ServiceUrl))
        {
            throw new InvalidOperationException(
                "Azure Blob Storage requires either ConnectionString or ServiceUrl to be configured.");
        }
    }
}
