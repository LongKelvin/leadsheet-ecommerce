using NotificationService.Application.Services;
using Microsoft.Extensions.Logging;

namespace NotificationService.Infrastructure.Email;

/// <summary>
/// Console-based email service for development/testing.
/// Logs emails instead of sending them.
/// </summary>
public sealed class ConsoleEmailService : IEmailService
{
    private readonly ILogger<ConsoleEmailService> _logger;

    public ConsoleEmailService(ILogger<ConsoleEmailService> logger)
    {
        _logger = logger;
    }

    public Task<EmailSendResult> SendTemplateEmailAsync(
        string recipientEmail,
        string? recipientName,
        string subject,
        string templateId,
        object templateData,
        CancellationToken cancellationToken = default)
    {
        var messageId = Guid.NewGuid().ToString();

        _logger.LogInformation(
            "EMAIL (Console Mode) - To: {RecipientEmail} ({RecipientName}), Subject: {Subject}, Template: {TemplateId}",
            recipientEmail, recipientName, subject, templateId);

        _logger.LogInformation("EMAIL DATA: {TemplateData}", System.Text.Json.JsonSerializer.Serialize(templateData));

        return Task.FromResult(EmailSendResult.Succeeded(messageId));
    }
}
