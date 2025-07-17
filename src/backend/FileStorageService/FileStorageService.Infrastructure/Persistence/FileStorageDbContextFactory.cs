using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using Shared.Infrastructure.Configurations;
using Shared.Infrastructure.Extensions;

namespace FileStorageService.Infrastructure.Persistence
{
    public class FileStorageDbContextFactory : IDesignTimeDbContextFactory<FileStorageDbContext>
    {
        public FileStorageDbContext CreateDbContext(string[] args)
        {
            // Load .env file manually for design-time commands
            EnvLoader.LoadEnvFromSolutionRoot();

            var connectionString = PostgresConnectionStringBuilder.BuildPostgresConnection(
                Environment.GetEnvironmentVariable("POSTGRES_HOST_LOCAL") ?? "localhost",
                Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? "5432",
                Environment.GetEnvironmentVariable("FILE_DB_NAME")!,
                Environment.GetEnvironmentVariable("POSTGRES_USER")!,
                Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")!
            );

            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Unable to build connection string. Check environment variables: POSTGRES_HOST, POSTGRES_PORT, FILE_DB_NAME, POSTGRES_USER, POSTGRES_PASSWORD");

            var optionsBuilder = new DbContextOptionsBuilder<FileStorageDbContext>();
            optionsBuilder.UseNpgsql(connectionString);

            return new FileStorageDbContext(optionsBuilder.Options);
        }
    }
}
