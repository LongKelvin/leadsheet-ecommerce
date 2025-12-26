using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Caching;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using StackExchange.Redis;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class CachingServiceExtensions
{
    private const string DefaultRedisConnection = "localhost:6379";

    public static IServiceCollection AddCachingServices(this IServiceCollection services, IConfiguration config)
    {
        var redisConnection = config["Redis:ConnectionString"];
        
        // Skip Redis configuration if not provided (FileStorageService doesn't require Redis)
        if (string.IsNullOrWhiteSpace(redisConnection))
        {
            // Register a no-op cache service for services that don't need Redis
            services.AddScoped<ICacheService, NullCacheService>();
            return services;
        }

        try
        {
            var connectionMultiplexer = CreateConnectionMultiplexer(redisConnection);
            services.AddSingleton<IConnectionMultiplexer>(connectionMultiplexer);
            services.AddScoped<ICacheService, RedisCacheService>();
        }
        catch (Exception ex)
        {
            // Log warning and use null cache service if Redis connection fails
            Console.WriteLine($"[WARNING] Failed to connect to Redis: {ex.Message}. Using null cache service.");
            services.AddScoped<ICacheService, NullCacheService>();
        }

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

// Null implementation for services that don't need caching
public class NullCacheService : ICacheService
{
    public Task<T?> GetAsync<T>(string key) => Task.FromResult<T?>(default);
    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) => Task.CompletedTask;
    public Task RemoveAsync(string key) => Task.CompletedTask;
    public Task<bool> ExistsAsync(string key) => Task.FromResult(false);
}