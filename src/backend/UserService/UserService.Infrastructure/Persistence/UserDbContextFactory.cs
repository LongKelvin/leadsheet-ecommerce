using DotNetEnv;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using Shared.Infrastructure.Extensions;

namespace UserService.Infrastructure.Persistence
{
    public class UserDbContextFactory : IDesignTimeDbContextFactory<UserDbContext>
    {
        public UserDbContext CreateDbContext(string[] args)
        {
            // Load .env file manually for design-time commands
            var rootPath = Directory.GetParent(Directory.GetCurrentDirectory())!.FullName;
            var envPath = Path.Combine(rootPath, ".env");
            Env.Load(envPath);

            var connectionString = PostgresConnectionStringBuilder.BuildPostgresConnection(
                Environment.GetEnvironmentVariable("POSTGRES_HOST")!,
                Environment.GetEnvironmentVariable("POSTGRES_PORT")!,
                Environment.GetEnvironmentVariable("POSTGRES_DATABASE")!,
                Environment.GetEnvironmentVariable("POSTGRES_USER")!,
                Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")!
            );

            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("DATABASE_CONNECTION_STRING is not set in environment variables or .env file.");

            var optionsBuilder = new DbContextOptionsBuilder<UserDbContext>();
            optionsBuilder.UseNpgsql(connectionString);

            return new UserDbContext(optionsBuilder.Options);
        }
    }
}