using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using OrderService.Infrastructure.Data;
using Shared.Infrastructure.Configurations;

namespace OrderService.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for creating OrderDbContext instances for EF migrations.
/// This enables EF Core tools to create the DbContext without running the full application.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<OrderDbContext>
{
    public OrderDbContext CreateDbContext(string[] args)
    {
        // Load .env file manually for design-time commands
        EnvLoader.LoadEnvFromSolutionRoot();

        var optionsBuilder = new DbContextOptionsBuilder<OrderDbContext>();

        // Build connection string using environment variables or defaults for design time
        var connectionString = BuildDesignTimeConnectionString();

        optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
        {
            npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorCodesToAdd: null);
        });

        // Enable detailed errors for design time
        optionsBuilder.EnableDetailedErrors();
        optionsBuilder.EnableSensitiveDataLogging();

        return new OrderDbContext(optionsBuilder.Options);
    }

    private static string BuildDesignTimeConnectionString()
    {
        // Use environment variables if available, otherwise use development defaults
        var host = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost";
        var port = Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? "5432";
        var database = Environment.GetEnvironmentVariable("ORDER_DB_NAME") ?? "leadsheet_orders";
        var username = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "postgres";
        var password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "admin@123";

        return $"Host={host};Port={port};Database={database};Username={username};Password={password}";
    }
}
