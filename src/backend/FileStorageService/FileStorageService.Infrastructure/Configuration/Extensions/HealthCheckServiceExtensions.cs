using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using RabbitMQ.Client;

using Shared.Infrastructure.Extensions;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class HealthCheckServiceExtensions
{
    public static IServiceCollection AddHealthCheckServices(this IServiceCollection services, IConfiguration config)
    {
        var dbConnection = BuildPostgresConnectionString();
        var redisConnection = config["Redis:ConnectionString"] ?? "localhost:6379";
        var storageEndpoint = config["Storage:Endpoint"];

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

    private static string BuildPostgresConnectionString()
    {
        return PostgresConnectionStringBuilder.BuildPostgresConnection(
            Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
            Environment.GetEnvironmentVariable("POSTGRES_PORT")!,
            Environment.GetEnvironmentVariable("FILE_DB_NAME")!,
            Environment.GetEnvironmentVariable("POSTGRES_USER")!,
            Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")!
        );
    }
}