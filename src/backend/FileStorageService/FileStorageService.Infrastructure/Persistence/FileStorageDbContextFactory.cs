using FileStorageService.Infrastructure.Configuration;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace FileStorageService.Infrastructure.Persistence
{
    /// <summary>
    /// Design-time DbContext factory for EF Core migrations.
    /// Loads configuration from appsettings files and user secrets.
    /// </summary>
    public class FileStorageDbContextFactory : IDesignTimeDbContextFactory<FileStorageDbContext>
    {
        public FileStorageDbContext CreateDbContext(string[] args)
        {
            // Build configuration using the standard .NET configuration hierarchy
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Path.Combine(Directory.GetCurrentDirectory(), "..", "FileStorageService.Api"))
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddUserSecrets<FileStorageDbContextFactory>(optional: true)
                .AddEnvironmentVariables()
                .Build();

            var databaseOptions = configuration
                .GetSection(DatabaseOptions.SectionName)
                .Get<DatabaseOptions>();

            if (databaseOptions == null || string.IsNullOrWhiteSpace(databaseOptions.ConnectionString))
            {
                throw new InvalidOperationException(
                    "Database connection string not found. Ensure 'Database:ConnectionString' is set in user-secrets or environment variables. " +
                    "Run: dotnet user-secrets set \"Database:ConnectionString\" \"Host=localhost;Port=5432;Database=filestorage_db;Username=postgres;Password=yourpassword\"");
            }

            var optionsBuilder = new DbContextOptionsBuilder<FileStorageDbContext>();
            optionsBuilder.UseNpgsql(databaseOptions.ConnectionString);

            return new FileStorageDbContext(optionsBuilder.Options);
        }
    }
}
