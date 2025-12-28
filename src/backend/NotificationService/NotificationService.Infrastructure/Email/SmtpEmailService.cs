using MailKit.Net.Smtp;
using MimeKit;
using NotificationService.Application.Services;
using NotificationService.Application.Models.Email;
using NotificationService.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace NotificationService.Infrastructure.Email;

/// <summary>
/// SMTP-based email service implementation.
/// Uses MailKit for reliable email delivery with Razor template rendering.
/// </summary>
public sealed class SmtpEmailService : IEmailService
{
    private readonly SmtpOptions _smtpOptions;
    private readonly EmailOptions _emailOptions;
    private readonly IEmailTemplateRenderer _templateRenderer;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(
        IOptions<SmtpOptions> smtpOptions,
        IOptions<EmailOptions> emailOptions,
        IEmailTemplateRenderer templateRenderer,
        ILogger<SmtpEmailService> logger)
    {
        _smtpOptions = smtpOptions.Value;
        _emailOptions = emailOptions.Value;
        _templateRenderer = templateRenderer;
        _logger = logger;
    }

    public async Task<EmailSendResult> SendTemplateEmailAsync(
        string recipientEmail,
        string? recipientName,
        string subject,
        string templateId,
        object templateData,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Render email content from Razor template
            var htmlBody = await RenderTemplateAsync(templateId, templateData);

            // Create message
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_smtpOptions.FromName, _smtpOptions.FromEmail));
            message.To.Add(new MailboxAddress(recipientName ?? recipientEmail, recipientEmail));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = htmlBody,
                TextBody = StripHtml(htmlBody)
            };
            message.Body = bodyBuilder.ToMessageBody();

            // Send via SMTP
            using var client = new SmtpClient();

            // For development, accept any certificate
            if (_smtpOptions.IgnoreCertificateErrors)
            {
                client.ServerCertificateValidationCallback = (s, c, h, e) => true;
            }

            await client.ConnectAsync(_smtpOptions.Host, _smtpOptions.Port, MailKit.Security.SecureSocketOptions.StartTlsWhenAvailable, cancellationToken);

            if (!string.IsNullOrEmpty(_smtpOptions.Username) && !string.IsNullOrEmpty(_smtpOptions.Password))
            {
                await client.AuthenticateAsync(_smtpOptions.Username, _smtpOptions.Password, cancellationToken);
            }

            var messageId = await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation(
                "Email sent successfully to {RecipientEmail}, MessageId: {MessageId}, Template: {TemplateId}",
                recipientEmail, messageId, templateId);

            return EmailSendResult.Succeeded(messageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {RecipientEmail}, Template: {TemplateId}", 
                recipientEmail, templateId);
            return EmailSendResult.Failed(ex.Message);
        }
    }

    private async Task<string> RenderTemplateAsync(string templateId, object templateData)
    {
        // Map template IDs to template names and convert to strongly-typed models
        return templateId switch
        {
            "order-digital-delivery" => await RenderDigitalDeliveryAsync(templateData),
            _ => throw new InvalidOperationException($"Unknown template: {templateId}")
        };
    }

    private async Task<string> RenderDigitalDeliveryAsync(object data)
    {
        // Convert dynamic data to strongly-typed model
        var dynamicData = data as dynamic ?? throw new ArgumentException("Invalid template data for digital delivery");

        var model = new DigitalDeliveryEmailModel
        {
            RecipientName = dynamicData.BuyerName ?? "Customer",
            SupportEmail = _emailOptions.SupportEmail,
            OrderId = dynamicData.OrderId ?? "N/A",
            BuyerName = dynamicData.BuyerName ?? "Customer",
            ExpirationHours = dynamicData.ExpirationHours ?? 48,
            Items = ConvertToDeliveryItems(dynamicData.Items)
        };

        return await _templateRenderer.RenderAsync("DigitalDelivery", model);
    }

    private static List<DeliveryItem> ConvertToDeliveryItems(dynamic items)
    {
        var result = new List<DeliveryItem>();
        
        if (items == null) return result;

        foreach (var item in items)
        {
            DateTime expiresAt = DateTime.UtcNow.AddDays(2);
            
            if (item.ExpiresAt != null)
            {
                if (item.ExpiresAt is DateTime dt)
                {
                    expiresAt = dt;
                }
                else if (item.ExpiresAt is string expiresStr && DateTime.TryParse(expiresStr, out var parsedDate))
                {
                    expiresAt = parsedDate;
                }
            }

            result.Add(new DeliveryItem
            {
                Title = item.Title ?? "Untitled",
                DownloadUrl = item.DownloadUrl ?? "#",
                ExpiresAt = expiresAt
            });
        }

        return result;
    }

    private string StripHtml(string html)
    {
        // Simple HTML stripping for plain text version
        return System.Text.RegularExpressions.Regex.Replace(html, "<[^>]*>", " ")
            .Replace("&nbsp;", " ")
            .Replace("&amp;", "&")
            .Replace("  ", " ")
            .Trim();
    }
}
