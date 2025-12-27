using System.ComponentModel.DataAnnotations;

namespace NotificationService.Infrastructure.Configuration;

/// <summary>
/// Database connection options for NotificationService.
/// Binds to "ConnectionStrings" section in configuration.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>
    /// PostgreSQL connection string for the Notification database.
    /// </summary>
    [Required(ErrorMessage = "NotificationDbContext connection string is required")]
    public string NotificationDbContext { get; set; } = string.Empty;
}
