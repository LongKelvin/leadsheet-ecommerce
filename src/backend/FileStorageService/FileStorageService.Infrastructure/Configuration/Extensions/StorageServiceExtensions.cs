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
        var endpoint = config["Storage:Endpoint"];
        var accessKey = config["Storage:AccessKey"];
        var secretKey = config["Storage:SecretKey"];

        if (string.IsNullOrEmpty(endpoint))
        {
            throw new InvalidOperationException("Storage endpoint is required in configuration.");
        }

        return new StorageConfiguration(endpoint, accessKey, secretKey);
    }

    private static IMinioClient CreateMinioClient(IConfiguration config, StorageConfiguration storageConfig)
    {
        var minioUri = new Uri(storageConfig.Endpoint);
        var isHttps = storageConfig.Endpoint.StartsWith("https", StringComparison.OrdinalIgnoreCase);

        return new MinioClient()
            .WithEndpoint(minioUri.Host, minioUri.Port)
            .WithCredentials(
                config[storageConfig.AccessKey!] ?? string.Empty,
                config[storageConfig.SecretKey!] ?? string.Empty)
            .WithSSL(isHttps)
            .Build();
    }

    sealed record StorageConfiguration(string Endpoint, string? AccessKey, string? SecretKey);
}