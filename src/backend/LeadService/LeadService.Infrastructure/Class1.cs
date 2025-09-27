using LeadService.Domain.Interfaces;
using LeadService.Infrastructure.Persistence;
using LeadService.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shared.Infrastructure.Extensions;

namespace LeadService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Core Infrastructure
        services.AddDatabase(configuration);
        services.AddRepositories();

        return services;
    }

    private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = BuildPostgresConnectionString();
        
        // Configure NpgsqlDataSourceBuilder for optimal performance
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.EnableDynamicJson();
        var dataSource = dataSourceBuilder.Build();

        services.AddDbContext<LeadServiceDbContext>(options =>
        {
            options.UseNpgsql(dataSource, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null);
            });
            
            // Enable detailed errors only in development
            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (environment == "Development")
            {
                options.EnableDetailedErrors();
                options.EnableSensitiveDataLogging();
            }
            
            options.EnableServiceProviderCaching();
        });

        return services;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<ILeadSheetRepository, LeadSheetRepository>();
        
        return services;
    }

    private static string BuildPostgresConnectionString()
    {
        return PostgresConnectionStringBuilder.BuildPostgresConnection(
            Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
            Environment.GetEnvironmentVariable("POSTGRES_PORT")!,
            Environment.GetEnvironmentVariable("LEAD_DB_NAME")!,
            Environment.GetEnvironmentVariable("POSTGRES_USER")!,
            Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")!);
    }
}
