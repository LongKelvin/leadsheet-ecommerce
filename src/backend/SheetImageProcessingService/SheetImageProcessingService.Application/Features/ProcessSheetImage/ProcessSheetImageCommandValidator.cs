using FluentValidation;

namespace SheetImageProcessingService.Application.Features.ProcessSheetImage;

/// <summary>
/// Validator for <see cref="ProcessSheetImageCommand"/>.
/// </summary>
public sealed class ProcessSheetImageCommandValidator : AbstractValidator<ProcessSheetImageCommand>
{
    public ProcessSheetImageCommandValidator()
    {
        RuleFor(x => x.LeadSheetId)
            .NotEmpty()
            .WithMessage("LeadSheetId is required.");

        RuleFor(x => x.OriginalObjectKey)
            .NotEmpty()
            .WithMessage("OriginalObjectKey is required.")
            .Must(key => key.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            .WithMessage("OriginalObjectKey must point to a PDF file.");

        RuleFor(x => x.RetryAttempt)
            .GreaterThanOrEqualTo(0)
            .WithMessage("RetryAttempt must be non-negative.")
            .LessThanOrEqualTo(3)
            .WithMessage("Maximum retry attempts exceeded.");
    }
}
