// Ignore Spelling: Frontend Auth

namespace UserService.Contracts.Auth.Email
{

    public class EmailFrontendOptions
    {
        public string VerificationUrl { get; set; } = string.Empty;
        public string ResetPasswordUrl { get; set; } = string.Empty;
    }
}
