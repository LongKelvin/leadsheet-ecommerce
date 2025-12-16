using LeadService.Application.DTOs;

using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.PublishLeadSheet;

public record PublishLeadSheetCommand(Guid LeadSheetId, bool Publish = true) : IRequest<LeadSheetDto>;
