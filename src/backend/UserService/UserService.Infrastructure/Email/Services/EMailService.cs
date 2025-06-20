using MailKit.Net.Smtp;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using MimeKit;

using RazorLight;

using UserService.Application.Interfaces;
using UserService.Contracts.Auth.Email;

namespace UserService.Infrastructure.Email.Services
{
    public class EmailService(IOptions<EmailSettings> emailOptions, ILogger<EmailService> logger) : IEmailService
    {
        private readonly EmailSettings _settings = emailOptions.Value;
        private readonly ILogger<EmailService> _logger = logger;

        private readonly IRazorLightEngine _razorEngine = new RazorLightEngineBuilder()
            .UseFileSystemProject(GetEmailTemplatesPath())
            .UseMemoryCachingProvider()
            .Build();

        public static string GetEmailTemplatesPath()
        {
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(baseDirectory, "EmailTemplates");
        }

        public async Task SendVerificationEmailAsync(string to, string displayName, string verificationLink)
        {
            var model = new EmailTemplateModel
            {
                DisplayName = displayName,
                VerificationLink = verificationLink
            };

            string htmlBody;
            try
            {
                htmlBody = await _razorEngine.CompileRenderAsync("VerificationEmail.cshtml", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to render email template 'VerificationEmail.cshtml' for user {Email}", to);

                // Fallback hardcoded HTML content
                htmlBody = $@"
                    <html>
                        <body style=""font-family: Arial, sans-serif; line-height: 1.5;"">
                            <h2>Hello {displayName},</h2>
                            <p>Thank you for registering. Please verify your email address by clicking the link below:</p>
                            <p><a href=""{verificationLink}"">Verify Email</a></p>
                            <p>If you did not request this, please ignore this email.</p>
                            <hr />
                            <p>This is an automated message. Do not reply.</p>
                        </body>
                    </html>";
            }

            var message = BuildEmailMessage(to, "Confirm Your Registration - Lead Sheet E-Commerce", htmlBody);

            using var client = new SmtpClient();
            try
            {
                await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_settings.SmtpUsername, _settings.SmtpPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Verification email successfully sent to {Email}", to);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SMTP failure: Could not send verification email to {Email}", to);
                throw;
            }
        }

        private MimeMessage BuildEmailMessage(string to, string subject, string htmlBody)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = htmlBody };
            return message;
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            await SendEmail(to, subject, body);
        }

        private async Task<bool> SendEmail(string to, string subject, string body, string contentType = "text")
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
            message.To.Add(new MailboxAddress("", to));
            message.Subject = subject;
            message.Body = new TextPart(contentType) { Text = body };

            using var client = new SmtpClient();
            try
            {
                await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_settings.SmtpUsername, _settings.SmtpPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                _logger.LogInformation("Successfully sent email to {To}", to);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {To}: {Error}", to, ex.Message);
                throw;
            }
        }

        public async Task SendPasswordResetEmailAsync(string to, string displayName, string resetPasswordLink)
        {
            var model = new EmailTemplateModel
            {
                DisplayName = displayName,
                VerificationLink = resetPasswordLink
            };

            string htmlBody;
            try
            {
                htmlBody = await _razorEngine.CompileRenderAsync("ResetPasswordEmail.cshtml", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to render email template 'ResetPasswordEmail.cshtml' for user {Email}", to);

                // Fallback hardcoded HTML content for password reset
                htmlBody = $@"
                    <html>
                        <body style=""font-family: Arial, sans-serif; line-height: 1.5; background-color: #f4f4f4; padding: 20px;"">
                            <div style=""max-width: 600px; margin: auto; background-color: #ffffff; padding: 30px; border-radius: 6px; box-shadow: 0 2px 4px rgba(0,0,0,0.1);"">
                                <h2 style=""color: #2d3748;"">Hello {displayName},</h2>
                                <p style=""color: #333;"">We received a request to reset your password for your Lead Sheet E-Commerce account.</p>
                                <p style=""color: #333;"">Click the link below to set a new password:</p>
                                <p><a href=""{resetPasswordLink}"" style=""color: #3182ce;"">Reset Your Password</a></p>
                                <p style=""font-size: 14px; color: #666;"">If you did not request this, you can safely ignore this email.</p>
                                <hr style=""margin: 30px 0;"" />
                                <p style=""font-size: 12px; color: #999;"">This is an automated message. Please do not reply.</p>
                            </div>
                        </body>
                    </html>";
            }

            var message = BuildEmailMessage(to, "Reset Your Password - Lead Sheet E-Commerce", htmlBody);

            using var client = new SmtpClient();
            try
            {
                await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_settings.SmtpUsername, _settings.SmtpPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Verification email successfully sent to {Email}", to);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SMTP failure: Could not send verification email to {Email}", to);
                throw;
            }
        }
    }
}