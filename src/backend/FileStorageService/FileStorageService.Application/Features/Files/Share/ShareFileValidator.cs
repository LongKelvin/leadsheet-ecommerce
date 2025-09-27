using FluentValidation;

// Validates share file command (e.g., required fields, expiration logic).
namespace FileStorageService.Application.Features.Files.Share
{
    public class ShareFileValidator : AbstractValidator<ShareFileCommand>
    {
        public ShareFileValidator()
        {
            RuleFor(x => x.FileId).NotEmpty();
            RuleFor(x => x.SharerUserId).NotEmpty();
            RuleFor(x => x.RecipientUserId).NotEmpty();
            RuleFor(x => x.AuthToken).NotEmpty();
            RuleFor(x => x.Expiration).GreaterThan(DateTime.UtcNow).When(x => x.Expiration.HasValue);
        }
    }
}