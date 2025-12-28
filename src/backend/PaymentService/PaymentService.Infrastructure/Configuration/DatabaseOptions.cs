using System.ComponentModel.DataAnnotations;

namespace PaymentService.Infrastructure.Configuration;

/// <summary>
/// Database connection options for PaymentService.
/// Binds to "ConnectionStrings" section in configuration.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>
    /// PostgreSQL connection string for the Payment database.
    /// </summary>
    [Required(ErrorMessage = "PaymentDbContext connection string is required")]
    public string PaymentDbContext { get; set; } = string.Empty;
}
