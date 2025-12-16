using FluentValidation;

namespace LeadService.Application.Features.LeadSheets.Commands.PublishLeadSheet;

public class PublishLeadSheetValidator : AbstractValidator<PublishLeadSheetCommand>
{
    public PublishLeadSheetValidator()
    {
        RuleFor(x => x.LeadSheetId)
            .NotEmpty()
            .WithMessage("LeadSheet ID is required");
    }
}
