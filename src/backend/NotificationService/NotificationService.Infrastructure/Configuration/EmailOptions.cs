using System.ComponentModel.DataAnnotations;
using NotificationService.Application.Services;

namespace NotificationService.Infrastructure.Configuration;

/// <summary>
/// Email service configuration options.
/// Binds to "Email" section in configuration.
/// Implements IEmailDeliverySettings for Application layer access.
/// </summary>
public sealed class EmailOptions : IEmailDeliverySettings
{
    public const string SectionName = "Email";

    /// <summary>
    /// Email sending mode: "smtp" or "console".
    /// </summary>
    [Required(ErrorMessage = "Email Mode is required")]
    public string Mode { get; set; } = "console";

    /// <summary>
    /// Base URL for download links in emails.
    /// </summary>
    [Required(ErrorMessage = "Email BaseDownloadUrl is required")]
    public string BaseDownloadUrl { get; set; } = string.Empty;

    /// <summary>
    /// Support email address for footer.
    /// </summary>
    [Required(ErrorMessage = "Email SupportEmail is required")]
    [EmailAddress(ErrorMessage = "Email SupportEmail must be a valid email address")]
    public string SupportEmail { get; set; } = string.Empty;
}
