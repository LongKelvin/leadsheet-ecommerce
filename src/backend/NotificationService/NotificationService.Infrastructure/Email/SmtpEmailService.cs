using System.Text;
using MailKit.Net.Smtp;
using MimeKit;
using NotificationService.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace NotificationService.Infrastructure.Email;

/// <summary>
/// SMTP-based email service implementation.
/// Uses MailKit for reliable email delivery.
/// </summary>
public sealed class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
    {
        _configuration = configuration;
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
            // Get SMTP configuration
            var smtpHost = GetConfigValue("Smtp:Host", "localhost");
            var smtpPort = int.Parse(GetConfigValue("Smtp:Port", "587"));
            var smtpUser = GetConfigValue("Smtp:Username", "");
            var smtpPassword = GetConfigValue("Smtp:Password", "");
            var fromEmail = GetConfigValue("Smtp:FromEmail", "no-reply@leadsheets.com");
            var fromName = GetConfigValue("Smtp:FromName", "LeadSheets");

            // Build email content from template
            var htmlBody = RenderTemplate(templateId, templateData);

            // Create message
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromName, fromEmail));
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
            if (GetConfigValue("Smtp:IgnoreCertificateErrors", "false") == "true")
            {
                client.ServerCertificateValidationCallback = (s, c, h, e) => true;
            }

            await client.ConnectAsync(smtpHost, smtpPort, MailKit.Security.SecureSocketOptions.StartTlsWhenAvailable, cancellationToken);

            if (!string.IsNullOrEmpty(smtpUser) && !string.IsNullOrEmpty(smtpPassword))
            {
                await client.AuthenticateAsync(smtpUser, smtpPassword, cancellationToken);
            }

            var messageId = await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation(
                "Email sent successfully to {RecipientEmail}, MessageId: {MessageId}",
                recipientEmail, messageId);

            return EmailSendResult.Succeeded(messageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {RecipientEmail}", recipientEmail);
            return EmailSendResult.Failed(ex.Message);
        }
    }

    private string RenderTemplate(string templateId, object templateData)
    {
        // For now, use simple string replacement
        // In production, use a proper templating engine like Razor, Scriban, or Handlebars
        return templateId switch
        {
            "order-digital-delivery" => RenderDigitalDeliveryTemplate(templateData),
            _ => throw new InvalidOperationException($"Unknown template: {templateId}")
        };
    }

    private string RenderDigitalDeliveryTemplate(object data)
    {
        var templateData = data as dynamic ?? throw new ArgumentException("Invalid template data");

        var itemsHtml = new StringBuilder();
        foreach (var item in templateData.Items)
        {
            itemsHtml.AppendLine($@"
                <tr>
                    <td style='padding: 12px; border-bottom: 1px solid #eee;'>
                        <strong>{item.Title}</strong><br/>
                        <small style='color: #666;'>Expires: {item.ExpiresAt}</small>
                    </td>
                    <td style='padding: 12px; border-bottom: 1px solid #eee; text-align: right;'>
                        <a href='{item.DownloadUrl}' 
                           style='background-color: #4CAF50; color: white; padding: 10px 20px; text-decoration: none; border-radius: 4px; display: inline-block;'>
                            Download
                        </a>
                    </td>
                </tr>");
        }

        return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1'>
    <title>Your Purchase is Ready</title>
</head>
<body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px;'>
    <div style='background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0;'>
        <h1 style='color: white; margin: 0;'>Your LeadSheet Purchase is Ready!</h1>
    </div>
    
    <div style='background: #fff; padding: 30px; border: 1px solid #ddd; border-top: none; border-radius: 0 0 8px 8px;'>
        <p>Hi {templateData.BuyerName},</p>
        
        <p>Thank you for your purchase! Your lead sheet(s) are ready to download.</p>
        
        <div style='background: #f9f9f9; padding: 20px; border-radius: 8px; margin: 20px 0;'>
            <h3 style='margin-top: 0;'>Order #{templateData.OrderId}</h3>
            <table style='width: 100%; border-collapse: collapse;'>
                {itemsHtml}
            </table>
        </div>
        
        <div style='background: #fff3cd; border: 1px solid #ffc107; padding: 15px; border-radius: 8px; margin: 20px 0;'>
            <strong>Important:</strong> Download links expire in {templateData.ExpirationHours} hours.
            <br/>
            These links are tied to your email address. Please do not share them.
        </div>
        
        <p>If your links expire, you can request new ones from your order confirmation page.</p>
        
        <hr style='border: none; border-top: 1px solid #eee; margin: 30px 0;'/>
        
        <p style='color: #666; font-size: 14px;'>
            Need help? Contact us at <a href='mailto:{templateData.SupportEmail}'>{templateData.SupportEmail}</a>
        </p>
        
        <p style='color: #666; font-size: 14px;'>
            Happy playing!<br/>
            The LeadSheets Team
        </p>
    </div>
</body>
</html>";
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

    private string GetConfigValue(string key, string defaultValue)
    {
        var configValue = _configuration[key];
        if (string.IsNullOrEmpty(configValue))
            return defaultValue;

        // Check if it's a key reference
        if (configValue.All(char.IsUpper) || configValue.Contains('_'))
        {
            return _configuration[configValue] ?? defaultValue;
        }

        return configValue;
    }
}
