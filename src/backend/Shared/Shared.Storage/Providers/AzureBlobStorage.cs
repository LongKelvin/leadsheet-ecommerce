using Microsoft.Extensions.Logging;
using Shared.Storage.Abstractions;
using Shared.Storage.Configuration;

namespace Shared.Storage.Providers;

/// <summary>
/// Azure Blob Storage implementation of <see cref="IObjectStorage"/>.
/// This is a placeholder for future implementation.
/// </summary>
public class AzureBlobStorage : IObjectStorage
{
    private readonly ILogger<AzureBlobStorage> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AzureBlobStorage"/> class.
    /// </summary>
    /// <param name="connectionString">Azure Blob Storage connection string</param>
    /// <param name="logger">Optional logger for diagnostics</param>
    public AzureBlobStorage(string connectionString, ILogger<AzureBlobStorage>? logger = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<AzureBlobStorage>.Instance;

        _logger.LogWarning("AzureBlobStorage is not yet implemented. This is a placeholder.");
    }

    /// <summary>
    /// Initializes a new instance using configuration options.
    /// </summary>
    /// <param name="options">Azure Blob configuration options</param>
    /// <param name="logger">Optional logger for diagnostics</param>
    public AzureBlobStorage(AzureBlobOptions options, ILogger<AzureBlobStorage>? logger = null)
        : this(
            options?.ConnectionString ?? throw new ArgumentNullException(nameof(options)),
            logger)
    {
        options.Validate();
    }

    /// <inheritdoc />
    public Task<string> GetPresignedPutUrlAsync(
        string bucket,
        string key,
        TimeSpan expires,
        IDictionary<string, string>? metadata = null,
        CancellationToken ct = default)
    {
        throw new NotImplementedException("Azure Blob Storage provider is not yet implemented. Please use MinIO provider or implement this method.");
    }

    /// <inheritdoc />
    public Task<string> GetPresignedGetUrlAsync(
        string bucket,
        string key,
        TimeSpan expires,
        CancellationToken ct = default)
    {
        throw new NotImplementedException("Azure Blob Storage provider is not yet implemented. Please use MinIO provider or implement this method.");
    }

    /// <inheritdoc />
    public Task<Stream> DownloadObjectAsync(
        string bucket,
        string key,
        CancellationToken ct = default)
    {
        throw new NotImplementedException("Azure Blob Storage provider is not yet implemented. Please use MinIO provider or implement this method.");
    }

    /// <inheritdoc />
    public Task UploadStreamAsync(
        string bucket,
        string key,
        Stream data,
        string contentType,
        IDictionary<string, string>? metadata = null,
        CancellationToken ct = default)
    {
        throw new NotImplementedException("Azure Blob Storage provider is not yet implemented. Please use MinIO provider or implement this method.");
    }

    /// <inheritdoc />
    public Task<ObjectInfo> GetObjectInfoAsync(
        string bucket,
        string key,
        CancellationToken ct = default)
    {
        throw new NotImplementedException("Azure Blob Storage provider is not yet implemented. Please use MinIO provider or implement this method.");
    }

    /// <inheritdoc />
    public Task DeleteObjectAsync(
        string bucket,
        string key,
        CancellationToken ct = default)
    {
        throw new NotImplementedException("Azure Blob Storage provider is not yet implemented. Please use MinIO provider or implement this method.");
    }

    /// <inheritdoc />
    public Task<bool> ObjectExistsAsync(
        string bucket,
        string key,
        CancellationToken ct = default)
    {
        throw new NotImplementedException("Azure Blob Storage provider is not yet implemented. Please use MinIO provider or implement this method.");
    }
}
