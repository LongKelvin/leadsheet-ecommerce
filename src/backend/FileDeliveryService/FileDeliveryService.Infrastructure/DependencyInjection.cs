using FileDeliveryService.Application.Handlers;
using FileDeliveryService.Application.Services;
using FileDeliveryService.Domain.Repositories;
using FileDeliveryService.Infrastructure.Configuration;
using FileDeliveryService.Infrastructure.HttpClients;
using FileDeliveryService.Infrastructure.Messaging;
using FileDeliveryService.Infrastructure.Persistence;
using FileDeliveryService.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        // Configuration Options with fail-fast validation
        services.AddConfigurationOptions(configuration);

        // Database
        services.AddDatabase();

        // Repository
        services.AddScoped<IFileDeliveryRepository, FileDeliveryRepository>();

        // MinIO client
        services.AddMinioClient();

        // Storage URL service
        services.AddScoped<IStorageUrlService, MinioStorageUrlService>();

        // RabbitMQ services
        services.AddMessagingServices();

        // Handlers
        services.AddScoped<OrderPaidEventHandler>();
        services.AddScoped<DownloadRequestHandler>();
        services.AddScoped<ResendDeliveryHandler>();

        // HTTP clients
        services.AddHttpClients();

        // Health checks
        services.AddHealthChecks()
            .AddNpgSql(sp =>
            {
                var dbOptions = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
                return dbOptions.DeliveryDbContext;
            }, name: "database");

        return services;
    }

    private static void AddConfigurationOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<Configuration.RabbitMQOptions>()
            .Bind(configuration.GetSection(Configuration.RabbitMQOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ServiceBusOptions>()
            .Bind(configuration.GetSection(ServiceBusOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ServicesOptions>()
            .Bind(configuration.GetSection(ServicesOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DeliveryOptions>()
            .Bind(configuration.GetSection(DeliveryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AuthenticationOptions>()
            .Bind(configuration.GetSection(AuthenticationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }

    private static void AddDatabase(this IServiceCollection services)
    {
        services.AddDbContext<FileDeliveryDbContext>((sp, options) =>
        {
            var dbOptions = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            options.UseNpgsql(dbOptions.DeliveryDbContext, npgsqlOptions =>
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
    }

    private static void AddMinioClient(this IServiceCollection services)
    {
        services.AddSingleton<IMinioClient>(sp =>
        {
            var storageOptions = sp.GetRequiredService<IOptions<StorageOptions>>().Value;

            return new MinioClient()
                .WithEndpoint(storageOptions.Endpoint)
                .WithCredentials(storageOptions.AccessKey, storageOptions.SecretKey)
                .WithSSL(storageOptions.UseSSL)
                .Build();
        });
    }

    private static void AddMessagingServices(this IServiceCollection services)
    {
        // Register event publishers - Service Bus takes priority when configured
        services.AddSingleton<ServiceBusEventPublisher>();
        services.AddSingleton<RabbitMQEventPublisher>();
        
        // Register IEventPublisher that selects based on configuration
        services.AddSingleton<IEventPublisher>(sp =>
        {
            var serviceBusOptions = sp.GetRequiredService<IOptions<ServiceBusOptions>>().Value;
            if (serviceBusOptions.IsConfigured)
            {
                return sp.GetRequiredService<ServiceBusEventPublisher>();
            }
            return sp.GetRequiredService<RabbitMQEventPublisher>();
        });

        // Register background consumers - both check their configuration internally
        services.AddHostedService<OrderPaidEventConsumer>();
        services.AddHostedService<ServiceBusOrderPaidEventConsumer>();
    }

    private static void AddHttpClients(this IServiceCollection services)
    {
        services.AddHttpClient<ILeadServiceClient, LeadServiceClient>((sp, client) =>
        {
            var servicesOptions = sp.GetRequiredService<IOptions<ServicesOptions>>().Value;
            client.BaseAddress = new Uri(servicesOptions.LeadService.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });
    }
}
