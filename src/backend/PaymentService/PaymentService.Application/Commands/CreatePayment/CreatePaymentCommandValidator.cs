using FluentValidation;

namespace PaymentService.Application.Commands.CreatePayment;

/// <summary>
/// Validator for CreatePaymentCommand.
/// Enforces business rule: Payment Service only handles paid orders (amount > 0).
/// </summary>
public sealed class CreatePaymentCommandValidator : AbstractValidator<CreatePaymentCommand>
{
    public CreatePaymentCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty()
            .WithMessage("Order ID is required.");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.AmountInCents)
            .GreaterThan(0)
            .WithMessage("Payment amount must be greater than zero. Free orders should not call Payment Service.");

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3)
            .WithMessage("Currency must be a valid 3-letter ISO 4217 code (e.g., 'USD').");

        RuleFor(x => x.Provider)
            .IsInEnum()
            .WithMessage("Invalid payment provider specified.");
    }
}
