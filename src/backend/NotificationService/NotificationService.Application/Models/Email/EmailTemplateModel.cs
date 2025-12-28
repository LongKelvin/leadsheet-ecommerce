namespace NotificationService.Application.Models.Email;

/// <summary>
/// Base class for email template models.
/// All email templates must inherit from this class.
/// </summary>
public abstract class EmailTemplateModel
{
    /// <summary>
    /// Recipient's name for personalization
    /// </summary>
    public string RecipientName { get; init; } = string.Empty;

    /// <summary>
    /// Support email address to display in footer
    /// </summary>
    public string SupportEmail { get; init; } = string.Empty;
}
