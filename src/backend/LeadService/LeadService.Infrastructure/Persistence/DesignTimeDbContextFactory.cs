using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;
using Shared.Infrastructure.Extensions;

namespace LeadService.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for creating LeadServiceDbContext instances for EF migrations
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<LeadServiceDbContext>
{
    public LeadServiceDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<LeadServiceDbContext>();

        // Build connection string using environment variables or defaults for design time
        var connectionString = BuildDesignTimeConnectionString();

        // Configure NpgsqlDataSourceBuilder
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.EnableDynamicJson();
        var dataSource = dataSourceBuilder.Build();

        optionsBuilder.UseNpgsql(dataSource, npgsqlOptions =>
        {
            npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorCodesToAdd: null);
        });

        // Enable detailed errors for design time
        optionsBuilder.EnableDetailedErrors();
        optionsBuilder.EnableSensitiveDataLogging();

        return new LeadServiceDbContext(optionsBuilder.Options);
    }

    private static string BuildDesignTimeConnectionString()
    {
        // Use environment variables if available, otherwise use development defaults
        var host = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost";
        var port = Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? "5432";
        var database = Environment.GetEnvironmentVariable("LEAD_DB_NAME") ?? "leadsheet_leads";
        var username = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "postgres";
        var password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "password";

        return PostgresConnectionStringBuilder.BuildPostgresConnection(
            host, port, database, username, password);
    }
}