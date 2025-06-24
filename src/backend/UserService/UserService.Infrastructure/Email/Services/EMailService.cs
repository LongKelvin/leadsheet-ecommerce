using MailKit.Net.Smtp;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using MimeKit;

using UserService.Application.Common.Models.Email;
using UserService.Application.Interfaces;

namespace UserService.Infrastructure.Email.Services
{
    public class EmailService(
        IOptions<EmailSettings> emailOptions,
        ILogger<EmailService> logger,
        IEmailTemplateRenderer templateRenderer) : IEmailService
    {
        private readonly EmailSettings _settings = emailOptions.Value;
        private readonly ILogger<EmailService> _logger = logger;
        private readonly IEmailTemplateRenderer _templateRenderer = templateRenderer;

        public async Task SendVerificationEmailAsync(string to, string displayName, string verificationLink)
        {
            var model = new EmailVerificationTemplateModel
            {
                UserName = displayName,
                ConfirmationLink = verificationLink
            };

            var subject = "Confirm Your Registration - Lead Sheet E-Commerce";
            var htmlBody = await TryRenderTemplateAsync("VerificationEmail.cshtml", model, to)
                           ?? GetDefaultVerificationTemplate(displayName, verificationLink);

            await SendEmailInternalAsync(to, subject, htmlBody);
        }

        public async Task SendPasswordResetEmailAsync(string to, string displayName, string resetPasswordLink)
        {
            var model = new EmailPasswordResetModel
            {
                UserName = displayName,
                ResetLink = resetPasswordLink
            };

            var subject = "Reset Your Password - Lead Sheet E-Commerce";
            var htmlBody = await TryRenderTemplateAsync("ResetPasswordEmail.cshtml", model, to)
                           ?? GetDefaultPasswordResetTemplate(displayName, resetPasswordLink);

            await SendEmailInternalAsync(to, subject, htmlBody);
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            await SendEmailInternalAsync(to, subject, body, "text");
        }

        #region Private helpers

        private async Task<string?> TryRenderTemplateAsync(string templateName, object model, string to)
        {
            try
            {
                var result = await _templateRenderer.RenderAsync(templateName, model);
                if (string.IsNullOrWhiteSpace(result))
                    throw new Exception("Rendered template was empty.");

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to render email template '{Template}' for user {Email}", templateName, to);
                return null;
            }
        }

        private async Task SendEmailInternalAsync(string to, string subject, string body, string contentType = "html")
        {
            var message = new MimeMessage
            {
                Subject = subject,
                Body = new TextPart(contentType) { Text = body }
            };
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
            message.To.Add(MailboxAddress.Parse(to));

            using var client = new SmtpClient();
            try
            {
                await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_settings.SmtpUsername, _settings.SmtpPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Email successfully sent to {Email}", to);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SMTP failure: Could not send email to {Email}", to);
                throw;
            }
        }

        private static string GetDefaultVerificationTemplate(string name, string link) => $@"
            <html>
                <body style='font-family: Arial, sans-serif; line-height: 1.5;'>
                    <h2>Hello {name},</h2>
                    <p>Thank you for registering. Please verify your email by clicking the link below:</p>
                    <p><a href='{link}'>Verify Email</a></p>
                    <p>If you did not request this, please ignore this message.</p>
                    <hr />
                    <p>This is an automated message. Do not reply.</p>
                </body>
            </html>";

        private static string GetDefaultPasswordResetTemplate(string name, string link) => $@"
            <html>
                <body style='font-family: Arial, sans-serif; background-color: #f4f4f4; padding: 20px;'>
                    <div style='max-width: 600px; margin: auto; background: #fff; padding: 30px; border-radius: 6px;'>
                        <h2>Hello {name},</h2>
                        <p>We received a request to reset your password.</p>
                        <p><a href='{link}' style='color: #3182ce;'>Reset Your Password</a></p>
                        <p>If you didn’t request this, ignore this email.</p>
                        <hr />
                        <p style='font-size: 12px;'>This is an automated message. Do not reply.</p>
                    </div>
                </body>
            </html>";
    }

    #endregion Private helpers
}