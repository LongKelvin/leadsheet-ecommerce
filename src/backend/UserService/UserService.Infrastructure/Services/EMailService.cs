using Microsoft.Extensions.Logging;
using UserService.Infrastructure.Services.Interfaces;

namespace UserService.Infrastructure.Services
{
    public class EmailService(ILogger<EmailService> logger) : IEmailService
    {
        private readonly ILogger<EmailService> _logger = logger;

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            // Stub: Log email for development; replace with SMTP/SendGrid in production
            _logger.LogInformation("Sending email to {To}: Subject={Subject}, Body={Body}", to, subject, body);
            await Task.CompletedTask; // Simulate async operation
        }
    }
}