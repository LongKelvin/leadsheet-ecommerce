// Ignore Spelling: Validators Validator

using FileStorageService.Api.Models;

using FluentValidation;

namespace FileStorageService.Api.Validators
{
    public class ShareFileRequestValidator : AbstractValidator<ShareFileRequest>
    {
        public ShareFileRequestValidator()
        {
            RuleFor(x => x.FileId)
                .NotEmpty().WithMessage("FileId is required.");
            RuleFor(x => x.UserIds)
                .NotNull().NotEmpty().WithMessage("UserIds are required.");
            RuleFor(x => x.Permissions)
                .NotNull().NotEmpty().WithMessage("Permissions are required.");
        }
    }
}
