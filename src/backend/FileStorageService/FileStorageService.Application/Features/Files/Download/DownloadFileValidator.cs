// Ignore Spelling: Validator

using FluentValidation;

// Validates download file query (e.g., required fields).
namespace FileStorageService.Application.Features.Files.Download
{
    public class DownloadFileValidator : AbstractValidator<DownloadFileQuery>
    {
        public DownloadFileValidator()
        {
            RuleFor(x => x.FileId).NotEmpty();
            RuleFor(x => x.UserId).NotEmpty();
            RuleFor(x => x.AuthToken).NotEmpty();
        }
    }
}