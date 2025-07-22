// Ignore Spelling: Mq

using FileStorageService.Infrastructure.Configuration.Extensions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FileStorageService.Infrastructure.Configuration;

public static class ServiceCollectionExtensions
{
    //public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    //{
    //    services.AddFileStorageInfrastructure(config);
    //    services.AddOthersInfrastructureService();

    //    return services;
    //}

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services
            .AddDatabaseServices()
            .AddStorageServices(config)
            .AddCachingServices(config)
            .AddMessagingServices(config)
            .AddHealthCheckServices(config);

        return services;
    }
}