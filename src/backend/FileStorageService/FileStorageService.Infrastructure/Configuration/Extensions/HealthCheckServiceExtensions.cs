using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using RabbitMQ.Client;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class HealthCheckServiceExtensions
{
    public static IServiceCollection AddHealthCheckServices(this IServiceCollection services, IConfiguration config)
    {
        // Get options from configuration - these are validated at startup via ValidateOnStart()
        var databaseOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>();
        var redisOptions = config.GetSection(RedisOptions.SectionName).Get<RedisOptions>();
        var storageOptions = config.GetSection(MinIOOptions.SectionName).Get<MinIOOptions>();

        var dbConnection = databaseOptions?.ConnectionString ?? throw new InvalidOperationException("Database connection string not configured");
        var redisConnection = redisOptions?.ConnectionString ?? "localhost:6379";
        var storageEndpoint = storageOptions?.Endpoint;

        services.AddHealthChecks()
            .AddNpgSql(dbConnection, name: "PostgreSQL")
            .AddRedis(redisConnection, name: "Redis")
            .AddRabbitMQ(
                factory: sp => sp.GetRequiredService<IConnection>(),
                name: "RabbitMQ",
                timeout: TimeSpan.FromSeconds(15))
            .AddCheck("MinIO Health", () => CheckMinioHealth(storageEndpoint),
                timeout: TimeSpan.FromSeconds(10));

        return services;
    }

    private static HealthCheckResult CheckMinioHealth(string? storageEndpoint)
    {
        if (string.IsNullOrEmpty(storageEndpoint))
        {
            return HealthCheckResult.Unhealthy("Storage endpoint is not configured");
        }

        try
        {
            var isHttps = storageEndpoint.StartsWith("https", StringComparison.OrdinalIgnoreCase);
            var cleanEndpoint = storageEndpoint.Replace("http://", "").Replace("https://", "");
            var healthUrl = $"{(isHttps ? "https" : "http")}://{cleanEndpoint}/minio/health/live";

            using var client = new HttpClient();
            var response = client.GetAsync(healthUrl).Result;

            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy($"MinIO returned status code: {response.StatusCode}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"MinIO health check failed: {ex.Message}");
        }
    }
}