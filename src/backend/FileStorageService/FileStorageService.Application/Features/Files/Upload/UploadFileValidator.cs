using FileStorageService.Application.Common.Constants;

using FluentValidation;

// Validates file type, size, and naming conventions for upload.
namespace FileStorageService.Application.Features.Files.Upload
{
    public class UploadFileValidator : AbstractValidator<UploadFileCommand>
    {
        public UploadFileValidator()
        {
            RuleFor(x => x.File.ContentType).Must(BeAllowedType).WithMessage("Invalid file type.");
            RuleFor(x => x.File.Size).LessThanOrEqualTo(FileConstants.MaxFileSize).WithMessage("File size exceeded.");
            // ... other rules
        }

        private bool BeAllowedType(string contentType)
        {
            return FileConstants.AllowedContentTypes.Contains(contentType);
        }
    }
}