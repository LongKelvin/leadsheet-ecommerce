using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Storage.MinIO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Minio;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class StorageServiceExtensions
{
    public static IServiceCollection AddStorageServices(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<IMinioClient>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<MinIOOptions>>().Value;
            
            var isHttps = options.Endpoint.StartsWith("https", StringComparison.OrdinalIgnoreCase);
            
            var minioUri = new Uri(
                isHttps ? options.Endpoint :
                options.Endpoint.StartsWith("http://") ? options.Endpoint :
                $"http://{options.Endpoint}"
            );
            
            var port = minioUri.Port > 0 ? minioUri.Port : (isHttps ? 443 : 9000);
            
            return new MinioClient()
                .WithEndpoint(minioUri.Host, port)
                .WithCredentials(options.AccessKey, options.SecretKey)
                .WithSSL(isHttps)
                .Build();
        });

        services.AddScoped<IFileStorageService, MinioFileStorageService>();

        return services;
    }
}