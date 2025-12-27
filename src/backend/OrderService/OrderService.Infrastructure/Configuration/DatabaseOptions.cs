using System.ComponentModel.DataAnnotations;

namespace OrderService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for database connection.
/// Secrets are loaded from user-secrets in Development or environment variables in Production.
/// </summary>
public class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>
    /// PostgreSQL connection string for OrderDbContext.
    /// </summary>
    [Required(ErrorMessage = "ConnectionStrings:OrderDbContext is required")]
    public string OrderDbContext { get; init; } = default!;
}
