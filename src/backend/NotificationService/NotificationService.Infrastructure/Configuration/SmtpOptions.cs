using System.ComponentModel.DataAnnotations;

namespace NotificationService.Infrastructure.Configuration;

/// <summary>
/// SMTP server configuration options.
/// Binds to "Smtp" section in configuration.
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    /// <summary>
    /// SMTP server hostname.
    /// </summary>
    [Required(ErrorMessage = "Smtp Host is required")]
    public string Host { get; set; } = string.Empty;

    /// <summary>
    /// SMTP server port.
    /// </summary>
    [Range(1, 65535, ErrorMessage = "Smtp Port must be between 1 and 65535")]
    public int Port { get; set; } = 587;

    /// <summary>
    /// SMTP username for authentication.
    /// </summary>
    [Required(ErrorMessage = "Smtp Username is required")]
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// SMTP password for authentication.
    /// </summary>
    [Required(ErrorMessage = "Smtp Password is required")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Email address to send from.
    /// </summary>
    [Required(ErrorMessage = "Smtp FromEmail is required")]
    [EmailAddress(ErrorMessage = "Smtp FromEmail must be a valid email address")]
    public string FromEmail { get; set; } = string.Empty;

    /// <summary>
    /// Display name for the sender.
    /// </summary>
    public string FromName { get; set; } = "LeadSheets";

    /// <summary>
    /// Whether to ignore SSL certificate errors (development only).
    /// </summary>
    public bool IgnoreCertificateErrors { get; set; } = false;
}
