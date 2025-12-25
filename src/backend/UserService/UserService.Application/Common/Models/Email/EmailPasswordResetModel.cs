namespace UserService.Application.Common.Models.Email
{
    /// <summary>
    /// Model for the password reset email template.
    /// </summary>
    public class EmailPasswordResetModel
    {
        public string UserName { get; set; } = string.Empty;
        public string ResetLink { get; set; } = string.Empty;
    }
}