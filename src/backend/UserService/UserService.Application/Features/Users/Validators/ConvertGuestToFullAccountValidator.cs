using FluentValidation;
using UserService.Application.Features.Users.Commands;

namespace UserService.Application.Features.Users.Validators;

public sealed class ConvertGuestToFullAccountValidator : AbstractValidator<ConvertGuestToFullAccountCommand>
{
    public ConvertGuestToFullAccountValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters")
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter")
            .Matches(@"[0-9]").WithMessage("Password must contain at least one digit")
            .Matches(@"[\W_]").WithMessage("Password must contain at least one special character");
    }
}
