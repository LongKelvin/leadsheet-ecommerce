using LeadService.Application.DTOs;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetsPaginated;

public record GetLeadSheetsPaginatedQuery(
    int PageNumber = 1,
    int PageSize = 10,
    bool PublishedOnly = true) : IRequest<IEnumerable<LeadSheetDto>>;