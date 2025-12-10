using Microsoft.Extensions.Logging;
using Minio;
using Minio.DataModel.Args;
using Shared.Storage.Abstractions;
using Shared.Storage.Configuration;
using Shared.Storage.Exceptions;

namespace Shared.Storage.Providers;

/// <summary>
/// MinIO implementation of <see cref="IObjectStorage"/> using the official MinIO .NET SDK.
/// Supports MinIO and any S3-compatible storage service.
/// </summary>
public class MinioObjectStorage : IObjectStorage
{
    private readonly IMinioClient _client;
    private readonly ILogger<MinioObjectStorage> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MinioObjectStorage"/> class.
    /// </summary>
    /// <param name="endpoint">The MinIO server endpoint (e.g., "localhost:9000")</param>
    /// <param name="accessKey">The access key for authentication</param>
    /// <param name="secretKey">The secret key for authentication</param>
    /// <param name="useSsl">Whether to use SSL/TLS. Default is true.</param>
    /// <param name="region">Optional region for the MinIO server</param>
    /// <param name="logger">Optional logger for diagnostics</param>
    /// <exception cref="ArgumentNullException">Thrown when required parameters are null or empty</exception>
    public MinioObjectStorage(
        string endpoint,
        string accessKey,
        string secretKey,
        bool useSsl = true,
        string? region = null,
        ILogger<MinioObjectStorage>? logger = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint, nameof(endpoint));
        ArgumentException.ThrowIfNullOrWhiteSpace(accessKey, nameof(accessKey));
        ArgumentException.ThrowIfNullOrWhiteSpace(secretKey, nameof(secretKey));

        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<MinioObjectStorage>.Instance;

        // Parse endpoint to extract host and port
        var uri = ParseEndpoint(endpoint, useSsl);
        var port = uri.Port > 0 ? uri.Port : (useSsl ? 443 : 9000);

        _logger.LogInformation(
            "Initializing MinIO client - Host: {Host}, Port: {Port}, SSL: {UseSsl}, Region: {Region}",
            uri.Host, port, useSsl, region ?? "default");

        var clientBuilder = new MinioClient()
            .WithEndpoint(uri.Host, port)
            .WithCredentials(accessKey, secretKey)
            .WithSSL(useSsl);

        if (!string.IsNullOrWhiteSpace(region))
        {
            clientBuilder = clientBuilder.WithRegion(region);
        }

        _client = clientBuilder.Build();
    }

    /// <summary>
    /// Initializes a new instance using configuration options.
    /// </summary>
    /// <param name="options">MinIO configuration options</param>
    /// <param name="logger">Optional logger for diagnostics</param>
    public MinioObjectStorage(MinioOptions options, ILogger<MinioObjectStorage>? logger = null)
        : this(
            options?.Endpoint ?? throw new ArgumentNullException(nameof(options)),
            options.AccessKey,
            options.SecretKey,
            options.UseSsl,
            options.Region,
            logger)
    {
        options.Validate();
    }

    /// <inheritdoc />
    public async Task<string> GetPresignedPutUrlAsync(
        string bucket,
        string key,
        TimeSpan expires,
        IDictionary<string, string>? metadata = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket, nameof(bucket));
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        if (expires <= TimeSpan.Zero)
        {
            throw new ArgumentException("Expiration time must be positive.", nameof(expires));
        }

        try
        {
            var args = new PresignedPutObjectArgs()
                .WithBucket(bucket)
                .WithObject(key)
                .WithExpiry((int)expires.TotalSeconds);

            // Note: MinIO SDK doesn't support metadata in presigned PUT URLs
            // Metadata must be sent by the client during the actual PUT request
            if (metadata?.Any() == true)
            {
                _logger.LogWarning(
                    "Metadata provided for presigned PUT URL, but MinIO SDK does not support metadata in presigned URLs. " +
                    "Client must include metadata in the actual PUT request headers.");
            }

            var url = await _client.PresignedPutObjectAsync(args);

            _logger.LogDebug("Generated presigned PUT URL for {Bucket}/{Key} valid for {Expires}",
                bucket, key, expires);

            return url;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate presigned PUT URL for {Bucket}/{Key}", bucket, key);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<string> GetPresignedGetUrlAsync(
        string bucket,
        string key,
        TimeSpan expires,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket, nameof(bucket));
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        if (expires <= TimeSpan.Zero)
        {
            throw new ArgumentException("Expiration time must be positive.", nameof(expires));
        }

        try
        {
            var args = new PresignedGetObjectArgs()
                .WithBucket(bucket)
                .WithObject(key)
                .WithExpiry((int)expires.TotalSeconds);

            var url = await _client.PresignedGetObjectAsync(args);

            _logger.LogDebug("Generated presigned GET URL for {Bucket}/{Key} valid for {Expires}",
                bucket, key, expires);

            return url;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate presigned GET URL for {Bucket}/{Key}", bucket, key);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Stream> DownloadObjectAsync(
        string bucket,
        string key,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket, nameof(bucket));
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        try
        {
            var memoryStream = new MemoryStream();
            var args = new GetObjectArgs()
                .WithBucket(bucket)
                .WithObject(key)
                .WithCallbackStream(stream => stream.CopyTo(memoryStream));

            await _client.GetObjectAsync(args, ct);
            memoryStream.Position = 0;

            _logger.LogDebug("Downloaded object {Bucket}/{Key}, size: {Size} bytes",
                bucket, key, memoryStream.Length);

            return memoryStream;
        }
        catch (Minio.Exceptions.ObjectNotFoundException ex)
        {
            _logger.LogWarning("Object not found: {Bucket}/{Key}", bucket, key);
            throw new ObjectNotFoundException(bucket, key, ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to download object {Bucket}/{Key}", bucket, key);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UploadStreamAsync(
        string bucket,
        string key,
        Stream data,
        string contentType,
        IDictionary<string, string>? metadata = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket, nameof(bucket));
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));
        ArgumentNullException.ThrowIfNull(data, nameof(data));
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType, nameof(contentType));

        try
        {
            // Ensure bucket exists
            await EnsureBucketExistsAsync(bucket, ct);

            var args = new PutObjectArgs()
                .WithBucket(bucket)
                .WithObject(key)
                .WithStreamData(data)
                .WithObjectSize(data.Length)
                .WithContentType(contentType);

            // Add metadata if provided
            if (metadata?.Any() == true)
            {
                args = args.WithHeaders(metadata);
            }

            await _client.PutObjectAsync(args, ct);

            _logger.LogDebug("Uploaded object {Bucket}/{Key}, size: {Size} bytes, content-type: {ContentType}",
                bucket, key, data.Length, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload object {Bucket}/{Key}", bucket, key);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ObjectInfo> GetObjectInfoAsync(
        string bucket,
        string key,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket, nameof(bucket));
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        try
        {
            var args = new StatObjectArgs()
                .WithBucket(bucket)
                .WithObject(key);

            var stat = await _client.StatObjectAsync(args, ct);

            var info = new ObjectInfo(
                Etag: stat.ETag,
                Size: stat.Size,
                LastModified: stat.LastModified,
                ContentType: stat.ContentType);

            _logger.LogDebug("Retrieved object info for {Bucket}/{Key}: {Size} bytes",
                bucket, key, info.Size);

            return info;
        }
        catch (Minio.Exceptions.ObjectNotFoundException ex)
        {
            _logger.LogWarning("Object not found: {Bucket}/{Key}", bucket, key);
            throw new ObjectNotFoundException(bucket, key, ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get object info for {Bucket}/{Key}", bucket, key);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task DeleteObjectAsync(
        string bucket,
        string key,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket, nameof(bucket));
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        try
        {
            var args = new RemoveObjectArgs()
                .WithBucket(bucket)
                .WithObject(key);

            await _client.RemoveObjectAsync(args, ct);

            _logger.LogDebug("Deleted object {Bucket}/{Key}", bucket, key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete object {Bucket}/{Key}", bucket, key);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> ObjectExistsAsync(
        string bucket,
        string key,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket, nameof(bucket));
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));

        try
        {
            var args = new StatObjectArgs()
                .WithBucket(bucket)
                .WithObject(key);

            await _client.StatObjectAsync(args, ct);
            return true;
        }
        catch (Minio.Exceptions.ObjectNotFoundException)
        {
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if object exists {Bucket}/{Key}", bucket, key);
            throw;
        }
    }

    /// <summary>
    /// Ensures that a bucket exists, creating it if necessary.
    /// </summary>
    private async Task EnsureBucketExistsAsync(string bucket, CancellationToken ct)
    {
        try
        {
            var args = new BucketExistsArgs().WithBucket(bucket);
            var exists = await _client.BucketExistsAsync(args, ct);

            if (!exists)
            {
                _logger.LogInformation("Bucket {Bucket} does not exist, creating...", bucket);
                var makeArgs = new MakeBucketArgs().WithBucket(bucket);
                await _client.MakeBucketAsync(makeArgs, ct);
                _logger.LogInformation("Bucket {Bucket} created successfully", bucket);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to ensure bucket {Bucket} exists", bucket);
            throw;
        }
    }

    /// <summary>
    /// Parses the endpoint string into a URI.
    /// </summary>
    private static Uri ParseEndpoint(string endpoint, bool useSsl)
    {
        if (endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            endpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(endpoint);
        }

        var scheme = useSsl ? "https" : "http";
        return new Uri($"{scheme}://{endpoint}");
    }
}
