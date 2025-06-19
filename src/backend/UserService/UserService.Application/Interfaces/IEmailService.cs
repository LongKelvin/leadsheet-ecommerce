namespace UserService.Application.Interfaces
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string body);
        Task SendPasswordResetEmailAsync(string to, string displayName, string resetPasswordLink);
        Task SendVerificationEmailAsync(string to, string displayName, string verificationLink);
    }
}