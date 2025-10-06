using LeadService.Application.DTOs;
using LeadService.Application.Common;
using LeadService.Domain.Enums;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Queries.GetMyLeadSheets;

/// <summary>
/// Query for retrieving current user's leadsheets with pagination and optional status filtering
/// </summary>
public record GetMyLeadSheetsQuery(
    Guid UserId,
    int PageNumber = 1,
    int PageSize = 10,
    LeadSheetStatus? Status = null
) : IRequest<PaginatedResult<LeadSheetDto>>;