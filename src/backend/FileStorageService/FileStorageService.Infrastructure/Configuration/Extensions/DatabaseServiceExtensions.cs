using System.Text.Json;

using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Npgsql;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class DatabaseServiceExtensions
{
    public static IServiceCollection AddDatabaseServices(this IServiceCollection services)
    {
        services.AddDbContext<FileStorageDbContext>((serviceProvider, options) =>
        {
            var dbOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            // Configure NpgsqlDataSourceBuilder
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(dbOptions.ConnectionString);
            dataSourceBuilder
                .EnableDynamicJson()
                .ConfigureJsonOptions(new JsonSerializerOptions { AllowOutOfOrderMetadataProperties = true });

            // Build the data source
            var dataSource = dataSourceBuilder.Build();

            options.UseNpgsql(dataSource);
            options.EnableSensitiveDataLogging(false);
            options.EnableServiceProviderCaching();
        });

        services.AddScoped<IMetadataRepository, EfCoreMetadataRepository>();

        return services;
    }
}