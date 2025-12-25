using FluentValidation;

// Validates delete file command (e.g., required fields).
namespace FileStorageService.Application.Features.Files.Delete
{
    public class DeleteFileValidator : AbstractValidator<DeleteFileCommand>
    {
        public DeleteFileValidator()
        {
            RuleFor(x => x.FileId).NotEmpty();
            RuleFor(x => x.UserId).NotEmpty();
            RuleFor(x => x.AuthToken).NotEmpty();
        }
    }
}