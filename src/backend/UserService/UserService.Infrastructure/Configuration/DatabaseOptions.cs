using System.ComponentModel.DataAnnotations;

namespace UserService.Infrastructure.Configuration;

/// <summary>
/// Database connection configuration options.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>
    /// PostgreSQL connection string for UserDbContext.
    /// </summary>
    [Required(ErrorMessage = "ConnectionStrings:UserDbContext is required")]
    public string UserDbContext { get; init; } = default!;
}
