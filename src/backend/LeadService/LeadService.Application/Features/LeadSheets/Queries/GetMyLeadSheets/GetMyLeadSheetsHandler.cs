using LeadService.Application.DTOs;
using LeadService.Application.Common;
using LeadService.Application.Mappers;
using LeadService.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LeadService.Application.Features.LeadSheets.Queries.GetMyLeadSheets;

/// <summary>
/// Handler for retrieving current user's leadsheets with pagination and optional status filtering
/// </summary>
public class GetMyLeadSheetsHandler : IRequestHandler<GetMyLeadSheetsQuery, PaginatedResult<LeadSheetDto>>
{
    private readonly ILeadSheetRepository _repository;
    private readonly ILogger<GetMyLeadSheetsHandler> _logger;

    public GetMyLeadSheetsHandler(ILeadSheetRepository repository, ILogger<GetMyLeadSheetsHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<PaginatedResult<LeadSheetDto>> Handle(GetMyLeadSheetsQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Retrieving leadsheets for user {UserId} with page {PageNumber}, size {PageSize}, status {Status}",
            request.UserId, request.PageNumber, request.PageSize, request.Status);

        try
        {
            IEnumerable<Domain.Entities.LeadSheet> leadSheets;
            int totalCount;

            if (request.Status.HasValue)
            {
                // Filter by status first, then by user
                var statusLeadSheets = await _repository.GetByStatusAsync(request.Status.Value, request.PageNumber, request.PageSize, cancellationToken);
                leadSheets = statusLeadSheets.Where(x => x.CreatedBy == request.UserId);
                totalCount = await _repository.CountByStatusAsync(request.Status.Value, cancellationToken);
            }
            else
            {
                // Get user's leadsheets with pagination
                leadSheets = await _repository.GetByCreatedByPaginatedAsync(request.UserId, request.PageNumber, request.PageSize, cancellationToken);
                totalCount = await _repository.CountByCreatedByAsync(request.UserId, cancellationToken);
            }

            var items = leadSheets.Select(LeadSheetMapper.ToDto);

            var result = new PaginatedResult<LeadSheetDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };

            _logger.LogInformation("Successfully retrieved {Count} leadsheets (total: {TotalCount}) for user {UserId}",
                items.Count(), totalCount, request.UserId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving leadsheets for user {UserId}", request.UserId);
            throw;
        }
    }
}