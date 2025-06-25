// Ignore Spelling: Validator Validators

using FluentValidation;

using UserService.Application.Features.Users.Commands;

namespace UserService.Application.Features.Users.Validators
{
    public class UpdateUserProfileCommandValidator : AbstractValidator<UpdateUserProfileCommand>
    {
        public UpdateUserProfileCommandValidator()
        {
            RuleFor(x => x.UserId)
                .NotEmpty().WithMessage("User ID is required.");

            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("First name is required.")
                .MaximumLength(50).WithMessage("First name cannot exceed 50 characters.");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("Last name is required.")
                .MaximumLength(50).WithMessage("Last name cannot exceed 50 characters.");

            RuleFor(x => x.PhoneNumber)
                .Matches(@"^\+?[1-9]\d{1,14}$").When(x => !string.IsNullOrEmpty(x.PhoneNumber)) // E.164 format-ish
                .WithMessage("Invalid phone number format.");

            RuleFor(x => x.DateOfBirth)
                .LessThan(DateTime.UtcNow.AddYears(-13)).When(x => x.DateOfBirth.HasValue) // Example: min age 13
                .WithMessage("User must be at least 13 years old.");

            RuleFor(x => x.ProfilePictureUrl)
                .Matches(@"^(http(s?):)([/|.|\w|\s|-])*\.(?:jpg|jpeg|gif|png)$")
                .When(x => !string.IsNullOrEmpty(x.ProfilePictureUrl))
                .WithMessage("Invalid profile picture URL format.");

            RuleFor(x => x.Bio)
                .MaximumLength(500).WithMessage("Bio cannot exceed 500 characters.");
        }
    }
}
