using NotificationService.Domain.Enums;

namespace NotificationService.Domain.Entities;

/// <summary>
/// Record of email notifications sent.
/// </summary>
public sealed class EmailNotification
{
    public Guid Id { get; private set; }
    public string RecipientEmail { get; private set; } = string.Empty;
    public string? RecipientName { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public EmailType EmailType { get; private set; }
    public string TemplateId { get; private set; } = string.Empty;
    public string? TemplateData { get; private set; }
    public EmailStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? ExternalMessageId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public int AttemptCount { get; private set; }

    // Reference fields
    public Guid? OrderId { get; private set; }
    public Guid? UserId { get; private set; }

    private EmailNotification() { }

    public static EmailNotification Create(
        string recipientEmail,
        string? recipientName,
        string subject,
        EmailType emailType,
        string templateId,
        string? templateData,
        Guid? orderId = null,
        Guid? userId = null)
    {
        return new EmailNotification
        {
            Id = Guid.NewGuid(),
            RecipientEmail = recipientEmail,
            RecipientName = recipientName,
            Subject = subject,
            EmailType = emailType,
            TemplateId = templateId,
            TemplateData = templateData,
            Status = EmailStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            AttemptCount = 0,
            OrderId = orderId,
            UserId = userId
        };
    }

    public void MarkAsSent(string? externalMessageId = null)
    {
        Status = EmailStatus.Sent;
        SentAt = DateTime.UtcNow;
        ExternalMessageId = externalMessageId;
        AttemptCount++;
    }

    public void MarkAsFailed(string errorMessage)
    {
        Status = EmailStatus.Failed;
        ErrorMessage = errorMessage;
        AttemptCount++;
    }

    public void MarkAsBounced(string? reason = null)
    {
        Status = EmailStatus.Bounced;
        ErrorMessage = reason;
    }
}
