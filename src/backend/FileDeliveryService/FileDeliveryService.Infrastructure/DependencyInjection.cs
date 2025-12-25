using FileDeliveryService.Application.Handlers;
using FileDeliveryService.Application.Services;
using FileDeliveryService.Domain.Repositories;
using FileDeliveryService.Infrastructure.HttpClients;
using FileDeliveryService.Infrastructure.Messaging;
using FileDeliveryService.Infrastructure.Persistence;
using FileDeliveryService.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Minio;

namespace FileDeliveryService.Infrastructure;

/// <summary>
/// Infrastructure layer dependency injection configuration.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Build PostgreSQL connection string using double-indirection pattern
        var connectionString = BuildPostgresConnectionString(configuration);

        // Register DbContext
        services.AddDbContext<FileDeliveryDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.MigrationsAssembly(typeof(FileDeliveryDbContext).Assembly.FullName);
                npgsqlOptions.CommandTimeout(30);
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
            });

            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (environment == "Development")
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        // Register repository
        services.AddScoped<IFileDeliveryRepository, FileDeliveryRepository>();

        // Register MinIO client
        services.AddSingleton<IMinioClient>(sp =>
        {
            var endpoint = GetConfigValue(configuration, configuration["Storage:Endpoint"], "localhost:9000");
            var accessKey = GetConfigValue(configuration, configuration["Storage:AccessKey"], "minioadmin");
            var secretKey = GetConfigValue(configuration, configuration["Storage:SecretKey"], "minioadmin");
            var useSSL = GetConfigValue(configuration, configuration["Storage:UseSSL"], "false") == "true";

            return new MinioClient()
                .WithEndpoint(endpoint)
                .WithCredentials(accessKey, secretKey)
                .WithSSL(useSSL)
                .Build();
        });

        // Register storage URL service
        services.AddScoped<IStorageUrlService, MinioStorageUrlService>();

        // Register RabbitMQ services
        services.AddMessagingServices(configuration);

        // Register handlers
        services.AddScoped<OrderPaidEventHandler>();
        services.AddScoped<DownloadRequestHandler>();
        services.AddScoped<ResendDeliveryHandler>();

        // Register HTTP clients
        var leadServiceUrl = GetConfigValue(configuration, configuration["Services:LeadService:BaseUrl"], "http://localhost:5085");
        services.AddHttpClient<ILeadServiceClient, LeadServiceClient>(client =>
        {
            client.BaseAddress = new Uri(leadServiceUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Health checks
        services.AddHealthChecks()
            .AddNpgSql(connectionString, name: "database");

        return services;
    }

    private static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure RabbitMQ options
        var rabbitMqOptions = CreateRabbitMqOptions(configuration);
        services.AddSingleton(rabbitMqOptions);

        services.Configure<RabbitMQOptions>(opts =>
        {
            opts.HostName = rabbitMqOptions.HostName;
            opts.Port = rabbitMqOptions.Port;
            opts.UserName = rabbitMqOptions.UserName;
            opts.Password = rabbitMqOptions.Password;
            opts.VirtualHost = rabbitMqOptions.VirtualHost;
            opts.OrderPaidExchange = rabbitMqOptions.OrderPaidExchange;
            opts.OrderPaidQueue = rabbitMqOptions.OrderPaidQueue;
            opts.FileDeliveryExchange = rabbitMqOptions.FileDeliveryExchange;
        });

        // Register event publisher
        services.AddSingleton<IEventPublisher, RabbitMQEventPublisher>();

        // Register background consumer
        services.AddHostedService<OrderPaidEventConsumer>();

        return services;
    }

    private static RabbitMQOptions CreateRabbitMqOptions(IConfiguration config)
    {
        var rabbitSection = config.GetSection("RabbitMQ");

        var host = GetConfigValue(config, rabbitSection["Host"], "localhost");
        var port = GetConfigValue(config, rabbitSection["Port"], "5672");
        var username = GetConfigValue(config, rabbitSection["Username"], "leadsheet_rabbit");
        var password = GetConfigValue(config, rabbitSection["Password"], "admin@123");
        var virtualHost = GetConfigValue(config, rabbitSection["VirtualHost"], "/");

        return new RabbitMQOptions
        {
            HostName = host,
            Port = int.TryParse(port, out var portNum) ? portNum : 5672,
            UserName = username,
            Password = password,
            VirtualHost = virtualHost,
            OrderPaidExchange = "order.events",
            OrderPaidQueue = "filedelivery.order.paid",
            FileDeliveryExchange = "filedelivery.events"
        };
    }

    private static string BuildPostgresConnectionString(IConfiguration configuration)
    {
        var host = GetConfigValue(configuration, configuration["Database:Host"], "localhost");
        var port = GetConfigValue(configuration, configuration["Database:Port"], "5432");
        var database = GetConfigValue(configuration, configuration["Database:Database"], "leadsheet_delivery");
        var username = GetConfigValue(configuration, configuration["Database:Username"], "postgres");
        var password = GetConfigValue(configuration, configuration["Database:Password"], "postgres");

        return $"Host={host};Port={port};Database={database};Username={username};Password={password}";
    }

    private static string GetConfigValue(IConfiguration configuration, string? configValue, string defaultValue)
    {
        if (string.IsNullOrEmpty(configValue))
            return defaultValue;

        // If configValue looks like a key, resolve it
        if (configValue.All(char.IsUpper) || configValue.Contains('_'))
        {
            return configuration[configValue] ?? defaultValue;
        }

        return configValue;
    }
}
