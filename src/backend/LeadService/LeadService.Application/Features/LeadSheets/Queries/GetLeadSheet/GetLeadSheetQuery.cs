using LeadService.Application.DTOs;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheet;

public record GetLeadSheetQuery(Guid Id) : IRequest<LeadSheetDto?>;