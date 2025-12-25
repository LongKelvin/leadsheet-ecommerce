namespace UserService.Application.Common.Models.Email
{
    public class EmailFrontendOptions
    {
        public string ResetPasswordUrl { get; set; } = string.Empty;
        public string ConfirmationUrl { get; set; } = string.Empty;
    }
}