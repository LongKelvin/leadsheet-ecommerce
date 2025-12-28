using System.ComponentModel.DataAnnotations;

namespace UserService.Infrastructure.Configuration;

/// <summary>
/// Redis connection configuration options.
/// </summary>
public sealed class RedisOptions
{
    public const string SectionName = "Redis";

    [Required(ErrorMessage = "Redis:ConnectionString is required")]
    public string ConnectionString { get; init; } = default!;
}
