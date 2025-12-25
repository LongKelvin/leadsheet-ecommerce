using FluentValidation;

namespace OrderService.Application.Commands.CreateOrder;

/// <summary>
/// Validator for CreateOrderCommand ensuring business rules are met.
/// </summary>
public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.LeadSheetId)
            .NotEmpty()
            .WithMessage("LeadSheetId is required");

        RuleFor(x => x.Price)
            .GreaterThan(0)
            .WithMessage("Price must be greater than 0");

        RuleFor(x => x.Currency)
            .NotEmpty()
            .WithMessage("Currency is required")
            .Length(3)
            .WithMessage("Currency must be a 3-letter code (e.g., USD)");

        RuleFor(x => x.UserEmail)
            .NotEmpty()
            .WithMessage("UserEmail is required")
            .EmailAddress()
            .WithMessage("UserEmail must be a valid email address")
            .MaximumLength(255)
            .WithMessage("UserEmail must not exceed 255 characters");

        RuleFor(x => x.UserFullName)
            .NotEmpty()
            .WithMessage("UserFullName is required")
            .MaximumLength(255)
            .WithMessage("UserFullName must not exceed 255 characters");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .When(x => !x.IsAnonymousUser)
            .WithMessage("UserId is required for authenticated users");
    }
}
