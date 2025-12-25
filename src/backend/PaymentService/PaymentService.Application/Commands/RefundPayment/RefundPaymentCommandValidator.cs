using FluentValidation;

namespace PaymentService.Application.Commands.RefundPayment;

/// <summary>
/// Validator for RefundPaymentCommand.
/// Ensures refund request is well-formed before processing.
/// </summary>
public sealed class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
{
    public RefundPaymentCommandValidator()
    {
        RuleFor(x => x.PaymentId)
            .NotEmpty()
            .WithMessage("Payment ID is required.");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.Reason)
            .MaximumLength(500)
            .WithMessage("Refund reason must not exceed 500 characters.");

        RuleFor(x => x.IdempotencyKey)
            .MaximumLength(255)
            .When(x => !string.IsNullOrWhiteSpace(x.IdempotencyKey))
            .WithMessage("Idempotency key must not exceed 255 characters.");
    }
}
