using FluentValidation;

namespace OrderService.Application.Commands.FailOrder;

/// <summary>
/// Validator for FailOrderCommand.
/// </summary>
public sealed class FailOrderCommandValidator : AbstractValidator<FailOrderCommand>
{
    public FailOrderCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty()
            .WithMessage("OrderId is required");

        RuleFor(x => x.FailureReason)
            .NotEmpty()
            .WithMessage("FailureReason is required")
            .MaximumLength(500)
            .WithMessage("FailureReason must not exceed 500 characters");
    }
}
