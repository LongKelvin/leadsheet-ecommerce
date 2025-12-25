using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Caching;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using StackExchange.Redis;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class CachingServiceExtensions
{
    private const string DefaultRedisConnection = "localhost:6379";

    public static IServiceCollection AddCachingServices(this IServiceCollection services, IConfiguration config)
    {
        var redisConnection = config["Redis:ConnectionString"] ?? DefaultRedisConnection;
        var connectionMultiplexer = CreateConnectionMultiplexer(redisConnection);

        services.AddSingleton<IConnectionMultiplexer>(connectionMultiplexer);
        services.AddScoped<ICacheService, RedisCacheService>();

        return services;
    }

    private static ConnectionMultiplexer CreateConnectionMultiplexer(string connectionString)
    {
        var configuration = ConfigurationOptions.Parse(connectionString);
        configuration.AbortOnConnectFail = false;
        configuration.ConnectRetry = 3;
        configuration.ConnectTimeout = 5000;

        return ConnectionMultiplexer.Connect(configuration);
    }
}