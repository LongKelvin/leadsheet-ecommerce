// Ignore Spelling: Validator

using FluentValidation;

// Validates list files query (e.g., required fields).
namespace FileStorageService.Application.Features.Files.List
{
    public class ListFilesValidator : AbstractValidator<ListFilesQuery>
    {
        public ListFilesValidator()
        {
            RuleFor(x => x.UserId).NotEmpty();
            RuleFor(x => x.AuthToken).NotEmpty();
        }
    }
}