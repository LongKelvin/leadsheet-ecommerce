using System.ComponentModel.DataAnnotations;

namespace UserService.Application.Common.Models.Email
{
    public class EmailSettings
    {
        public const string SectionName = "EmailSettings";

        [Required(ErrorMessage = "EmailSettings:SmtpHost is required")]
        public string SmtpHost { get; set; } = string.Empty;

        [Range(1, 65535)]
        public int SmtpPort { get; set; }

        [Required(ErrorMessage = "EmailSettings:SmtpUsername is required")]
        public string SmtpUsername { get; set; } = string.Empty;

        [Required(ErrorMessage = "EmailSettings:SmtpPassword is required")]
        public string SmtpPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "EmailSettings:FromEmail is required")]
        [EmailAddress]
        public string FromEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "EmailSettings:FromName is required")]
        public string FromName { get; set; } = string.Empty;
    }
}