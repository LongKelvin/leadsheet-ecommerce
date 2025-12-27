using System.ComponentModel.DataAnnotations;

namespace FileDeliveryService.Infrastructure.Configuration;

/// <summary>
/// File delivery configuration options.
/// Binds to "Delivery" section in configuration.
/// </summary>
public sealed class DeliveryOptions
{
    public const string SectionName = "Delivery";

    /// <summary>
    /// Number of hours before download tokens expire.
    /// </summary>
    [Range(1, 168, ErrorMessage = "TokenValidityHours must be between 1 and 168 (7 days)")]
    public int TokenValidityHours { get; set; } = 48;

    /// <summary>
    /// TTL in minutes for redirect URLs.
    /// </summary>
    [Range(1, 60, ErrorMessage = "RedirectTtlMinutes must be between 1 and 60")]
    public int RedirectTtlMinutes { get; set; } = 30;

    /// <summary>
    /// Base URL for download links.
    /// </summary>
    [Required(ErrorMessage = "Delivery BaseDownloadUrl is required")]
    public string BaseDownloadUrl { get; set; } = string.Empty;
}
