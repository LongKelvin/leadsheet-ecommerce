// Ignore Spelling: Mq

using FileStorageService.Infrastructure.Configuration.Extensions;
using FileStorageService.Infrastructure.Messaging;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FileStorageService.Infrastructure.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Register configuration options with fail-fast validation
        services.AddConfigurationOptions(config);

        services
            .AddDatabaseServices()
            .AddStorageServices(config)
            .AddCachingServices(config)
            .AddMessagingServices(config)
            .AddHealthCheckServices(config);

        return services;
    }

    private static IServiceCollection AddConfigurationOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<MinIOOptions>()
            .Bind(config.GetSection(MinIOOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DatabaseOptions>()
            .Bind(config.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<MessageBusOptions>()
            .Bind(config.GetSection(MessageBusOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ServiceUrlsOptions>()
            .Bind(config.GetSection(ServiceUrlsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RedisOptions>()
            .Bind(config.GetSection(RedisOptions.SectionName));

        return services;
    }
}