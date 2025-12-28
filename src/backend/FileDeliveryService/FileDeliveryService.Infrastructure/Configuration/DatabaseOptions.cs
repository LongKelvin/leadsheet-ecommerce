using System.ComponentModel.DataAnnotations;

namespace FileDeliveryService.Infrastructure.Configuration;

/// <summary>
/// Database connection options for FileDeliveryService.
/// Binds to "ConnectionStrings" section in configuration.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>
    /// PostgreSQL connection string for the FileDelivery database.
    /// </summary>
    [Required(ErrorMessage = "DeliveryDbContext connection string is required")]
    public string DeliveryDbContext { get; set; } = string.Empty;
}
