using FileDeliveryService.Application.Services;
using FileDeliveryService.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
        IOptions<StorageOptions> storageOptions,
        ILogger<MinioStorageUrlService> logger)
    {
        _minioClient = minioClient;
        _logger = logger;

        // Use Options pattern - value already loaded from user-secrets/env vars (no double-indirection)
        _bucketName = storageOptions.Value.Bucket;
        
        if (string.IsNullOrEmpty(_bucketName))
        {
            throw new InvalidOperationException("Storage:Bucket is not configured. Check user-secrets or environment variables.");
        }

        _logger.LogInformation("MinIO bucket configured: {BucketName}", _bucketName);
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
