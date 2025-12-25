using FileDeliveryService.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Minio;
using Minio.DataModel.Args;

namespace FileDeliveryService.Infrastructure.Storage;

/// <summary>
/// Storage URL service implementation using MinIO.
/// </summary>
public sealed class MinioStorageUrlService : IStorageUrlService
{
    private readonly IMinioClient _minioClient;
    private readonly string _bucketName;
    private readonly ILogger<MinioStorageUrlService> _logger;

    public MinioStorageUrlService(
        IMinioClient minioClient,
        IConfiguration configuration,
        ILogger<MinioStorageUrlService> logger)
    {
        _minioClient = minioClient;
        _logger = logger;

        // Use double-indirection pattern: get env key from config, then get value from environment
        var bucketEnvKey = configuration["Storage:Bucket"];
        if (string.IsNullOrEmpty(bucketEnvKey))
        {
            throw new InvalidOperationException("Storage:Bucket configuration key is missing in appsettings.json");
        }

        _bucketName = Environment.GetEnvironmentVariable(bucketEnvKey)!;
        if (string.IsNullOrEmpty(_bucketName))
        {
            throw new InvalidOperationException($"Environment variable '{bucketEnvKey}' is not set or is empty.");
        }

        _logger.LogInformation("MinIO bucket configured: {BucketName} from env key {EnvKey}", _bucketName, bucketEnvKey);
    }

    public async Task<string> GeneratePresignedDownloadUrlAsync(string objectKey, TimeSpan validFor, CancellationToken cancellationToken = default)
    {
        try
        {
            var presignedUrl = await _minioClient.PresignedGetObjectAsync(new PresignedGetObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectKey)
                .WithExpiry((int)validFor.TotalSeconds));

            _logger.LogInformation(
                "Generated presigned download URL for {ObjectKey} valid for {ValidFor}",
                objectKey, validFor);

            return presignedUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate presigned URL for {ObjectKey}", objectKey);
            throw;
        }
    }

    public async Task<bool> FileExistsAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            await _minioClient.StatObjectAsync(new StatObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectKey), cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
