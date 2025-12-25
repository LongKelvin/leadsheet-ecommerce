using System.Text.Json;

using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Shared.Infrastructure.Extensions;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class DatabaseServiceExtensions
{
    public static IServiceCollection AddDatabaseServices(this IServiceCollection services)
    {
        var dbConnection = BuildPostgresConnectionString();
        ValidateConnectionString(dbConnection);

        // Configure NpgsqlDataSourceBuilder
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(dbConnection);
        dataSourceBuilder
            .EnableDynamicJson()
            .ConfigureJsonOptions(new JsonSerializerOptions { AllowOutOfOrderMetadataProperties = true });

        // Build the data source
        var dataSource = dataSourceBuilder.Build();

        // Register DbContext with the data source
        services.AddDbContext<FileStorageDbContext>(options =>
        {
            options.UseNpgsql(dataSource);
            options.EnableSensitiveDataLogging(false);
            options.EnableServiceProviderCaching();
        });

        services.AddScoped<IMetadataRepository, EfCoreMetadataRepository>();

        return services;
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

    private static void ValidateConnectionString(string connectionString)
    {
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("Database connection string is required. Please ensure all required environment variables are set.");
        }
    }
}