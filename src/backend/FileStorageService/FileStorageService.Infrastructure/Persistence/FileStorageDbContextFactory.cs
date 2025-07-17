using DotNetEnv;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FileStorageService.Infrastructure.Persistence
{
    public class FileStorageDbContextFactory : IDesignTimeDbContextFactory<FileStorageDbContext>
    {
        public FileStorageDbContext CreateDbContext(string[] args)
        {
            // Load .env file manually for design-time commands
            var rootPath = Directory.GetParent(Directory.GetCurrentDirectory())!.FullName;
            var envPath = Path.Combine(rootPath, ".env");
            Env.Load(envPath);

            var connectionString = Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("DATABASE_CONNECTION_STRING is not set in environment variables or .env file.");

            var optionsBuilder = new DbContextOptionsBuilder<FileStorageDbContext>();
            optionsBuilder.UseNpgsql(connectionString);

            return new FileStorageDbContext(optionsBuilder.Options);
        }
    }
}
