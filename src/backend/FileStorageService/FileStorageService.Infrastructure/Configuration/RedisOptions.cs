namespace FileStorageService.Infrastructure.Configuration;

/// <summary>
/// Redis cache configuration options
/// </summary>
public class RedisOptions
{
    public const string SectionName = "Redis";

    /// <summary>
    /// Redis connection string (e.g., localhost:6379)
    /// </summary>
    public string? ConnectionString { get; init; }
}
