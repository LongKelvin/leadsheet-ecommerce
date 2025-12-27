using System.ComponentModel.DataAnnotations;

namespace PaymentService.Infrastructure.Configuration;

/// <summary>
/// Redis cache configuration options.
/// Binds to "Redis" section in configuration.
/// </summary>
public sealed class RedisOptions
{
    public const string SectionName = "Redis";

    /// <summary>
    /// Redis connection string.
    /// </summary>
    [Required(ErrorMessage = "Redis ConnectionString is required")]
    public string ConnectionString { get; set; } = string.Empty;
}
