// Ignore Spelling: Auth

namespace UserService.Contracts.Auth.Email
{
    public class EmailTemplateModel
    {
        public string DisplayName { get; set; } = string.Empty;
        public string VerificationLink { get; set; } = string.Empty;
    }
}
