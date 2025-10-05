using LeadService.Application.DTOs;
using LeadService.Domain.Enums;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetsByStatus;

/// <summary>
/// Query for retrieving leadsheets filtered by status with pagination
/// </summary>
public record GetLeadSheetsByStatusQuery(
    LeadSheetStatus Status,
    int PageNumber = 1,
    int PageSize = 10
) : IRequest<IEnumerable<LeadSheetDto>>;