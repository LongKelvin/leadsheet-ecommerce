namespace NotificationService.Application.Services;

/// <summary>
/// Interface for email delivery settings.
/// Allows Application layer to access configuration without depending on Infrastructure.
/// </summary>
public interface IEmailDeliverySettings
{
    /// <summary>
    /// Base URL for download links in emails (e.g., http://localhost:5041).
    /// </summary>
    string BaseDownloadUrl { get; }

    /// <summary>
    /// Support email address for footer.
    /// </summary>
    string SupportEmail { get; }
}
