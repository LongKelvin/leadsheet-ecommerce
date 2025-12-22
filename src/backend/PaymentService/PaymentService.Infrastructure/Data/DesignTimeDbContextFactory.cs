using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Shared.Infrastructure.Extensions;

namespace PaymentService.Infrastructure.Data;

/// <summary>
/// Design-time factory for creating PaymentDbContext instances for EF Core migrations and tooling.
/// This is required for commands like: dotnet ef migrations add, dotnet ef database update
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PaymentDbContext>
{
    public PaymentDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PaymentDbContext>();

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

        // Create minimal service provider for design-time context
        // Note: DomainEventPublisher won't be available during migrations, but that's fine
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddLogging();
        var serviceProvider = serviceCollection.BuildServiceProvider();
        
        var logger = serviceProvider.GetRequiredService<ILogger<PaymentDbContext>>();

        return new PaymentDbContext(optionsBuilder.Options, serviceProvider, logger);
    }

    private static string BuildDesignTimeConnectionString()
    {
        // Try to read from environment variables first (from .env file or system environment)
        var host = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost";
        var port = Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? "5432";
        var database = Environment.GetEnvironmentVariable("PAYMENT_DB_NAME") ?? "leadsheet_payments";
        var username = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "postgres";
        var password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "admin@123";

        // Use the shared connection string builder
        return PostgresConnectionStringBuilder.BuildPostgresConnection(
            host, port, database, username, password);
    }
}
