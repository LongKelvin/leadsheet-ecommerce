using FluentValidation;

namespace OrderService.Application.Commands.CompleteOrder;

/// <summary>
/// Validator for CompleteOrderCommand.
/// </summary>
public sealed class CompleteOrderCommandValidator : AbstractValidator<CompleteOrderCommand>
{
    public CompleteOrderCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty()
            .WithMessage("OrderId is required");

        RuleFor(x => x.DeliveryFileId)
            .NotEmpty()
            .WithMessage("DeliveryFileId is required");

        RuleFor(x => x.DeliveryFileUrl)
            .NotEmpty()
            .WithMessage("DeliveryFileUrl is required")
            .MaximumLength(500)
            .WithMessage("DeliveryFileUrl must not exceed 500 characters");

        RuleFor(x => x.DeliveryFileExpiresAt)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("DeliveryFileExpiresAt must be in the future");
    }
}
