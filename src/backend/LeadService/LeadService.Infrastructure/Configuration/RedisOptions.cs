using System.ComponentModel.DataAnnotations;

namespace LeadService.Infrastructure.Configuration;

/// <summary>
/// Redis cache connection options
/// </summary>
public class RedisOptions
{
    public const string SectionName = "Redis";

    [Required(ErrorMessage = "Redis:ConnectionString is required")]
    public string ConnectionString { get; init; } = default!;
}
