using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OrderService.Domain.Repositories;
using OrderService.Infrastructure.Data;
using OrderService.Infrastructure.Repositories;

namespace OrderService.Infrastructure;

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

        // Register DbContext with PostgreSQL
        services.AddDbContext<OrderDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.MigrationsAssembly(typeof(OrderDbContext).Assembly.FullName);
                npgsqlOptions.CommandTimeout(30);
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
            });

            // Enable sensitive data logging in Development only
            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (environment == "Development")
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        // Register repositories
        services.AddScoped<IOrderRepository, EventStoreRepository>();
        services.AddScoped<IOrderReadModelRepository, OrderReadModelRepository>();

        // Health checks
        services.AddHealthChecks()
            .AddNpgSql(connectionString, name: "database");

        return services;
    }

    /// <summary>
    /// Build PostgreSQL connection string using double-indirection pattern.
    /// Example: appsettings.json has "Host": "POSTGRES_HOST", .env has POSTGRES_HOST=localhost.
    /// </summary>
    private static string BuildPostgresConnectionString(IConfiguration configuration)
    {
        var host = GetConfigValue(configuration, configuration["Database:Host"], "localhost");
        var port = GetConfigValue(configuration, configuration["Database:Port"], "5432");
        var database = GetConfigValue(configuration, configuration["Database:Database"], "orderservice_db");
        var username = GetConfigValue(configuration, configuration["Database:Username"], "postgres");
        var password = GetConfigValue(configuration, configuration["Database:Password"], "postgres");

        return $"Host={host};Port={port};Database={database};Username={username};Password={password}";
    }

    /// <summary>
    /// Resolve configuration value using double-indirection pattern.
    /// If configValue looks like a key (uppercase or contains underscore), resolve it.
    /// Otherwise, return configValue directly (Development mode).
    /// </summary>
    private static string GetConfigValue(IConfiguration configuration, string? configValue, string defaultValue)
    {
        if (string.IsNullOrEmpty(configValue))
            return defaultValue;

        // If configValue looks like a key (uppercase or contains underscore), resolve it
        if (configValue.All(char.IsUpper) || configValue.Contains('_'))
        {
            return configuration[configValue] ?? defaultValue;
        }

        // Otherwise, return direct value (Development mode)
        return configValue;
    }
}
