using Microsoft.Extensions.Configuration;

namespace Shared.Infrastructure.Extensions;

public static class PostgresConnectionStringBuilder
{
    public static string BuildPostgresConnection(this IConfiguration config, string databaseKey)
    {
        var host = config["POSTGRES_HOST"];
        var port = config["POSTGRES_PORT"];
        var user = config["POSTGRES_USER"];
        var pass = config["POSTGRES_PASSWORD"];
        var db = config[databaseKey];

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(port) ||
            string.IsNullOrWhiteSpace(user) ||
            string.IsNullOrWhiteSpace(pass) ||
            string.IsNullOrWhiteSpace(db))
        {
            throw new InvalidOperationException("Missing required PostgreSQL configuration values.");
        }

        return $"Host={host};Port={port};Database={db};Username={user};Password={pass}";
    }

    public static string BuildPostgresConnection(
    string host, string port, string database, string user, string password)
    {
        return $"Host={host};Port={port};Database={database};Username={user};Password={password}";
    }

}

