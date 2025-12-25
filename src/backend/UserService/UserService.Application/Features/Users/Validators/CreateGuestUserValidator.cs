using FluentValidation;
using UserService.Application.Features.Users.Commands;

namespace UserService.Application.Features.Users.Validators;

public sealed class CreateGuestUserValidator : AbstractValidator<CreateGuestUserCommand>
{
    public CreateGuestUserValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(255).WithMessage("Email must not exceed 255 characters");

        RuleFor(x => x.FullName)
            .MaximumLength(200).WithMessage("Full name must not exceed 200 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.FullName));
    }
}
