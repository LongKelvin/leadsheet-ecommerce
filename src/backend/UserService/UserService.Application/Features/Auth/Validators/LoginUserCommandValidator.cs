// Ignore Spelling: Auth Validators Validator

using FluentValidation;

using UserService.Application.Features.Auth.Commands;

namespace UserService.Application.Features.Auth.Validators
{
    public class LoginUserCommandValidator : AbstractValidator<LoginUserCommand>
    {
        public LoginUserCommandValidator()
        {
            RuleFor(x => x.EmailOrUserName)
                .NotEmpty().WithMessage("Email or User name is required.")
                .EmailAddress().WithMessage("A valid email address is required.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required.");
        }
    }
}
