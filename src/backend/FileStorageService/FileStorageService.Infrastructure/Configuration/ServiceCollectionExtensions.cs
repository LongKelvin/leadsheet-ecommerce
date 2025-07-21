using FileStorageService.Application.Common.Models;
using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Caching;
using FileStorageService.Infrastructure.Messaging;
using FileStorageService.Infrastructure.Persistence;
using FileStorageService.Infrastructure.Storage.MinIO;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Minio;

using RabbitMQ.Client;

using Shared.Infrastructure.Extensions;

using StackExchange.Redis;

namespace FileStorageService.Infrastructure.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddFileStorageInfrastructure(config);
        services.AddOthersInfrastructureService();

        return services;
    }

    public static IServiceCollection AddFileStorageInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // -------------------- MinIO client setup --------------------
        var storageEndpoint = config["Storage:Endpoint"];
        var storageAccessKey = config["Storage:AccessKey"];
        var storageSecretKey = config["Storage:SecretKey"];

        var isHttps = storageEndpoint!.StartsWith("https");

        var cleanEndpointForHealthCheck = storageEndpoint.Replace("http://", "").Replace("https://", "");

        services.AddSingleton(sp => new MinioClient()
            .WithEndpoint(storageEndpoint)
            .WithCredentials(storageAccessKey ?? string.Empty, storageSecretKey ?? string.Empty)
            .WithSSL(isHttps)
            .Build());

        services.AddScoped<IFileStorageService, MinioFileStorageService>();

        // -------------------- Redis setup --------------------
        var redisConnection = config["Redis:ConnectionString"] ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var configuration = ConfigurationOptions.Parse(redisConnection);
            configuration.AbortOnConnectFail = false;
            configuration.ConnectRetry = 3;
            configuration.ConnectTimeout = 5000;
            return ConnectionMultiplexer.Connect(configuration);
        });
        services.AddScoped<ICacheService, RedisCacheService>();

        // -------------------- EF Core (PostgreSQL) --------------------
        var dbConnection = PostgresConnectionStringBuilder.BuildPostgresConnection(
                Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
                Environment.GetEnvironmentVariable("POSTGRES_PORT")!,
                Environment.GetEnvironmentVariable("FILE_DB_NAME")!,
                Environment.GetEnvironmentVariable("POSTGRES_USER")!,
                Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")!
            );

        if (string.IsNullOrEmpty(dbConnection))
        {
            throw new InvalidOperationException("Database:ConnectionString is required in the configuration");
        }

        services.AddDbContext<FileStorageDbContext>(options =>
        {
            options.UseNpgsql(dbConnection);
            options.EnableSensitiveDataLogging(false);
            options.EnableServiceProviderCaching();
        });

        services.AddScoped<IMetadataRepository, EfCoreMetadataRepository>();

        // -------------------- RabbitMQ messaging --------------------
        // Configure RabbitMQ options by binding directly to the "RabbitMq" section.
        services.Configure<RabbitMqOptions>(config.GetSection("RabbitMq"));

        // Register RabbitMQ connection factory as singleton
        services.AddSingleton<IConnectionFactory>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<RabbitMqOptions>>().Value;
            // Provide defaults if the section is missing from configuration
            return new ConnectionFactory()
            {
                HostName = options.HostName,
                Port = options.Port == 0 ? 5672 : options.Port,
                UserName = options.UserName,
                Password = options.Password,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };
        });

        // Register RabbitMQ connection as singleton
        services.AddSingleton<IConnection>(sp =>
        {
            var factory = sp.GetRequiredService<IConnectionFactory>();
            return factory.CreateConnectionAsync().GetAwaiter().GetResult();
        });

        // Register RabbitMQ channel factory
        services.AddTransient<IChannel>(sp =>
        {
            var connection = sp.GetRequiredService<IConnection>();
            return connection.CreateChannelAsync().GetAwaiter().GetResult();
        });

        // Register messaging services
        services.AddScoped<IEventPublisher, RabbitMQEventPublisher>();
        services.AddScoped<IEventConsumer, RabbitMQEventConsumer>();

        // -------------------- Health checks --------------------
        // The health checks now use the variables defined at the top of this method
        services.AddHealthChecks()
            .AddNpgSql(dbConnection, name: "PostgreSQL")
            .AddRedis(redisConnection, name: "Redis")
            .AddRabbitMQ(
                factory: sp => sp.GetRequiredService<IConnection>(),
                name: "RabbitMQ",
                timeout: TimeSpan.FromSeconds(15))
            .AddCheck("MinIO Health", () =>
            {
                try
                {
                    using var client = new HttpClient();
                    var response = client.GetAsync($"{(isHttps ? "https" : "http")}://{cleanEndpointForHealthCheck}/minio/health/live").Result;
                    return response.IsSuccessStatusCode ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
                }
                catch
                {
                    return HealthCheckResult.Unhealthy();
                }
            }, timeout: TimeSpan.FromSeconds(10));

        return services;
    }

    public static IServiceCollection AddOthersInfrastructureService(this IServiceCollection services)
    {
        // TODO: Register external service clients once implementations are ready
        // For now, we'll use empty implementations to get the API working
        
        return services;
    }
}