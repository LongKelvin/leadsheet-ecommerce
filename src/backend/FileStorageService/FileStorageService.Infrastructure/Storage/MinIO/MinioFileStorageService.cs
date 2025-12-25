// Ignore Spelling: Minio

using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using Minio;
using Minio.DataModel.Args;

namespace FileStorageService.Infrastructure.Storage.MinIO;

public class MinioFileStorageService : IFileStorageService
{
    private readonly IMinioClient _minioClient;
    private readonly string _bucketName;
    private readonly string _minioEndpoint;
    private readonly ILogger<MinioFileStorageService> _logger;

    public MinioFileStorageService(IMinioClient minioClient, ILogger<MinioFileStorageService> logger, IConfiguration config)
    {
        _minioClient = minioClient;
        _logger = logger;

        // Use the double-indirection pattern: get env key from config, then get actual value from environment
        var bucketEnvKey = config["Storage:Bucket"];
        if (string.IsNullOrEmpty(bucketEnvKey))
        {
            throw new InvalidOperationException("Storage:Bucket configuration key is missing in appsettings.json");
        }

        _bucketName = Environment.GetEnvironmentVariable(bucketEnvKey)!;
        if (string.IsNullOrEmpty(_bucketName))
        {
            throw new InvalidOperationException($"Environment variable '{bucketEnvKey}' is not set or is empty. Please ensure the {bucketEnvKey} environment variable contains the bucket name.");
        }

        // Get MinIO endpoint for direct URL generation
        var endpointEnvKey = config["Storage:Endpoint"];
        if (string.IsNullOrEmpty(endpointEnvKey))
        {
            throw new InvalidOperationException("Storage:Endpoint configuration key is missing in appsettings.json");
        }

        _minioEndpoint = Environment.GetEnvironmentVariable(endpointEnvKey)!;
        if (string.IsNullOrEmpty(_minioEndpoint))
        {
            throw new InvalidOperationException($"Environment variable '{endpointEnvKey}' is not set or is empty. Please ensure the {endpointEnvKey} environment variable contains the MinIO endpoint.");
        }

        _logger.LogInformation("MinIO bucket name resolved: {BucketName} from environment variable {EnvKey}", _bucketName, bucketEnvKey);
        _logger.LogInformation("MinIO endpoint resolved: {Endpoint} from environment variable {EnvKey}", _minioEndpoint, endpointEnvKey);

        EnsureBucketExistsAsync().GetAwaiter().GetResult(); // or move to startup
    }

    public async Task<string> UploadFileAsync(
        ObjectKey objectKey,
        Stream content,
        ContentType contentType,
        FileSize fileSize,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var objectName = objectKey.Value;
            await _minioClient.PutObjectAsync(new PutObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithStreamData(content)
                .WithObjectSize(fileSize.Value)
                .WithContentType(contentType.Value), cancellationToken);
            _logger.LogInformation("File uploaded to MinIO: {ObjectName}", objectName);
            return objectName;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file to MinIO");
            throw new Domain.Exceptions.FileNotFoundException();
        }
    }

    public async Task<Stream> DownloadFileAsync(ObjectKey objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var objectName = objectKey.Value;
            var ms = new MemoryStream();
            await _minioClient.GetObjectAsync(new GetObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithCallbackStream((stream) => stream.CopyTo(ms)), cancellationToken);
            ms.Position = 0;
            _logger.LogInformation("File downloaded from MinIO: {ObjectName}", objectName);
            return ms;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading file from MinIO");
            throw new Domain.Exceptions.FileNotFoundException();
        }
    }

    public async Task DeleteFileAsync(ObjectKey objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var objectName = objectKey.Value;
            await _minioClient.RemoveObjectAsync(new RemoveObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName), cancellationToken);
            _logger.LogInformation("File deleted from MinIO: {ObjectName}", objectName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file from MinIO");
            throw new Domain.Exceptions.FileNotFoundException();
        }
    }

    public async Task<string> GenerateSecureUrlAsync(ObjectKey objectKey, TimeSpan validFor, CancellationToken cancellationToken = default)
    {
        try
        {
            var objectName = objectKey.Value;

            var presignedUrl = await _minioClient.PresignedGetObjectAsync(new PresignedGetObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithExpiry((int)validFor.TotalSeconds));

            _logger.LogInformation("Generated presigned URL for MinIO: {ObjectName}", objectName);
            return presignedUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating presigned URL for MinIO");
            throw new Domain.Exceptions.FileNotFoundException();
        }
    }

    public async Task<string> GenerateUploadUrlAsync(ObjectKey objectKey, ContentType contentType, TimeSpan validFor, CancellationToken cancellationToken = default)
    {
        try
        {
            var objectName = objectKey.Value;

            // Generate presigned URL without headers - the client will set the Content-Type during upload
            var presignedUrl = await _minioClient.PresignedPutObjectAsync(new PresignedPutObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithExpiry((int)validFor.TotalSeconds));

            _logger.LogInformation("Generated presigned upload URL for MinIO: {ObjectName} for ContentType: {ContentType} valid for {ValidFor}", 
                objectName, contentType.Value, validFor);
            return presignedUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating presigned upload URL for MinIO: {ObjectName}", objectKey.Value);
            throw;
        }
    }

    private async Task EnsureBucketExistsAsync()
    {
        try
        {
            bool found = await _minioClient.BucketExistsAsync(
           new BucketExistsArgs().WithBucket(_bucketName));

            if (!found)
            {
                await _minioClient.MakeBucketAsync(
                    new MakeBucketArgs().WithBucket(_bucketName));
            }
        }

        catch (Exception ex)
        {
            _logger.LogError(ex, ex.Message);
            await _minioClient.MakeBucketAsync(
                    new MakeBucketArgs().WithBucket(_bucketName));
        }


    }

    public async Task<bool> FileExistsAsync(ObjectKey objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var objectName = objectKey.Value;
            return await _minioClient.StatObjectAsync(new StatObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName), cancellationToken) != null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking file existence in MinIO");
            return false;
        }
    }

    public async Task<string> GetPublicUrlAsync(ObjectKey objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var objectName = objectKey.Value;

            // Check if the object is in a public path (thumbnails, audio previews, product images)
            if (IsPublicPath(objectName))
            {
                // Return direct URL for public content
                // Format: http://minio:9000/leadsheet-files/leadsheets/{id}/thumbnail/{fileId}.jpg
                // Note: In production with CDN, this would return CDN URL instead (e.g., https://cdn.leadsheet.com/...)
                var directUrl = $"{_minioEndpoint}/{_bucketName}/{objectName}";
                _logger.LogInformation("Generated direct public URL for MinIO object: {ObjectName} -> {Url}", objectName, directUrl);
                return directUrl;
            }

            // For non-public paths, fall back to presigned URL with long expiry
            // This handles edge cases where GetPublicUrlAsync is called on private content
            _logger.LogWarning("GetPublicUrlAsync called on non-public path: {ObjectName}. Falling back to presigned URL.", objectName);
            return await GenerateSecureUrlAsync(objectKey, TimeSpan.FromDays(7), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating public URL for MinIO object: {ObjectName}", objectKey.Value);
            throw new Domain.Exceptions.FileNotFoundException($"Failed to generate public URL for {objectKey.Value}");
        }
    }

    /// <summary>
    /// Determines if an object path represents public content that should be accessible without signed URLs.
    /// Public paths include: thumbnails, audio previews, product images.
    /// Private paths include: main purchased sheets, user avatars (require authentication).
    /// </summary>
    private bool IsPublicPath(string objectName)
    {
        // Public content paths (accessible via direct URL with bucket policy)
        // - leadsheets/{id}/thumbnail/{fileId}.jpg
        // - leadsheets/{id}/audio/{fileId}.mp3
        // - products/{id}/image/{fileId}.jpg
        
        var publicPatterns = new[]
        {
            "/thumbnail/",  // Leadsheet thumbnails
            "/audio/",      // Audio preview files (both leadsheet and user audio)
            "/products/"    // Product images
        };

        return publicPatterns.Any(pattern => objectName.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }
}