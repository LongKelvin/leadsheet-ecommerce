// Ignore Spelling: Validator Validators

using FileStorageService.Api.Models;

using FluentValidation;

namespace FileStorageService.Api.Validators
{
    public class UploadFileRequestValidator : AbstractValidator<UploadFileRequest>
    {
        public UploadFileRequestValidator()
        {
            RuleFor(x => x.File)
                .NotNull().WithMessage("File is required.");

            RuleFor(x => x.File.Length)
                .LessThanOrEqualTo(30 * 1024 * 1024)
                .WithMessage("Max file size is 10MB.");

            RuleFor(x => x.File.ContentType)
                .Must(type => type == "application/pdf" || type == "image/png" || type == "image/jpeg")
                .WithMessage("Only PDF, PNG, JPG files are allowed.");
        }
    }
}
