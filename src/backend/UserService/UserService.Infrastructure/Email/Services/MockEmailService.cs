using Microsoft.Extensions.Logging;
using UserService.Application.Interfaces;

namespace UserService.Infrastructure.Email.Services;

/// <summary>
/// Mock email service for testing when SMTP is unavailable.
/// Logs email attempts without actually sending.
/// </summary>
public class MockEmailService : IEmailService
{
    private readonly ILogger<MockEmailService> _logger;

    public MockEmailService(ILogger<MockEmailService> logger)
    {
        _logger = logger;
    }

    public Task SendVerificationEmailAsync(string email, string userName, string confirmationUrl)
    {
        _logger.LogWarning(
            "MOCK EMAIL: Would send verification email to {Email} for user {UserName}. Confirmation URL: {Url}",
            email, userName, confirmationUrl);
        
        return Task.CompletedTask;
    }

    public Task SendPasswordResetEmailAsync(string email, string userName, string resetUrl)
    {
        _logger.LogWarning(
            "MOCK EMAIL: Would send password reset email to {Email} for user {UserName}. Reset URL: {Url}",
            email, userName, resetUrl);
        
        return Task.CompletedTask;
    }
}
