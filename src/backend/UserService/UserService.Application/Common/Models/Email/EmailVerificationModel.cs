namespace UserService.Application.Common.Models.Email
{
    /// <summary>
    /// Model for the email verification template.
    /// This model resides in the Application layer as it's used by the EmailComposerService.
    /// </summary>
    public class EmailVerificationTemplateModel
    {
        public string UserName { get; set; } = string.Empty;
        public string ConfirmationLink { get; set; } = string.Empty;
    }
}