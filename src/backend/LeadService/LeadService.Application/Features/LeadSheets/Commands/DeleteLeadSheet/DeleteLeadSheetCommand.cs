using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.DeleteLeadSheet;

public record DeleteLeadSheetCommand(Guid Id) : IRequest<bool>;