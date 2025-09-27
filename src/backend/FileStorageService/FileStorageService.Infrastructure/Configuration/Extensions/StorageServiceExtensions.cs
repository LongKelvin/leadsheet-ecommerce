using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Storage.MinIO;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Minio;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class StorageServiceExtensions
{
    public static IServiceCollection AddStorageServices(this IServiceCollection services, IConfiguration config)
    {
        var storageConfig = ExtractStorageConfiguration(config);
        var minioClient = CreateMinioClient(config, storageConfig);

        services.AddSingleton(minioClient);
        services.AddScoped<IFileStorageService, MinioFileStorageService>();

        return services;
    }

    private static StorageConfiguration ExtractStorageConfiguration(IConfiguration config)
    {
        // Get environment variable keys from config (double-indirection pattern)
        var endpointKey = config["Storage:Endpoint"];
        var accessKeyEnvKey = config["Storage:AccessKey"];
        var secretKeyEnvKey = config["Storage:SecretKey"];

        if (string.IsNullOrEmpty(endpointKey))
        {
            throw new InvalidOperationException("Storage:Endpoint configuration key is required.");
        }

        if (string.IsNullOrEmpty(accessKeyEnvKey))
        {
            throw new InvalidOperationException("Storage:AccessKey configuration key is required.");
        }

        if (string.IsNullOrEmpty(secretKeyEnvKey))
        {
            throw new InvalidOperationException("Storage:SecretKey configuration key is required.");
        }

        // Get actual values from environment variables
        //var endpoint = Environment.GetEnvironmentVariable(endpointKey);

        var endpoint = endpointKey; // Directly use the value from config for endpoint

        var accessKey = Environment.GetEnvironmentVariable(accessKeyEnvKey);
        var secretKey = Environment.GetEnvironmentVariable(secretKeyEnvKey);

        if (string.IsNullOrEmpty(endpoint))
        {
            throw new InvalidOperationException($"Environment variable '{endpointKey}' is not set or is empty.");
        }

        if (string.IsNullOrEmpty(accessKey))
        {
            throw new InvalidOperationException($"Environment variable '{accessKeyEnvKey}' is not set or is empty.");
        }

        if (string.IsNullOrEmpty(secretKey))
        {
            throw new InvalidOperationException($"Environment variable '{secretKeyEnvKey}' is not set or is empty.");
        }

        return new StorageConfiguration(endpoint, accessKey, secretKey);
    }

    private static IMinioClient CreateMinioClient(IConfiguration config, StorageConfiguration storageConfig)
    {
        var minioUri = new Uri(storageConfig.Endpoint);
        var isHttps = storageConfig.Endpoint.StartsWith("https", StringComparison.OrdinalIgnoreCase);

        return new MinioClient()
            .WithEndpoint(minioUri.Host, minioUri.Port)
            .WithCredentials(storageConfig.AccessKey, storageConfig.SecretKey)
            .WithSSL(isHttps)
            .Build();
    }

    sealed record StorageConfiguration(string Endpoint, string AccessKey, string SecretKey);
}