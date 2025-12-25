namespace NotificationService.Application.Services;

/// <summary>
/// Service for sending emails.
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Sends a transactional email using a template.
    /// </summary>
    Task<EmailSendResult> SendTemplateEmailAsync(
        string recipientEmail,
        string? recipientName,
        string subject,
        string templateId,
        object templateData,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of email send operation.
/// </summary>
public sealed class EmailSendResult
{
    public bool Success { get; init; }
    public string? MessageId { get; init; }
    public string? ErrorMessage { get; init; }

    public static EmailSendResult Succeeded(string? messageId = null) => new()
    {
        Success = true,
        MessageId = messageId
    };

    public static EmailSendResult Failed(string errorMessage) => new()
    {
        Success = false,
        ErrorMessage = errorMessage
    };
}
