using LeadService.Application.DTOs;
using LeadService.Application.Common;
using LeadService.Domain.Enums;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetsWithFilters;

/// <summary>
/// Comprehensive query for retrieving leadsheets with advanced filtering and pagination
/// </summary>
public record GetLeadSheetsWithFiltersQuery(
    Guid? UserId = null,
    LeadSheetStatus? Status = null,
    bool? PublishedOnly = null,
    string? SearchTerm = null,
    string? Genre = null,
    string? Composer = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    DifficultyLevel? Difficulty = null,
    int PageNumber = 1,
    int PageSize = 10
) : IRequest<PaginatedResult<LeadSheetDto>>;