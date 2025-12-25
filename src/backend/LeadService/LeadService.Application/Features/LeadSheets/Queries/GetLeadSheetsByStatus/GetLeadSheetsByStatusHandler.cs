using LeadService.Application.DTOs;
using LeadService.Application.Mappers;
using LeadService.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetsByStatus;

/// <summary>
/// Handler for retrieving leadsheets filtered by status
/// </summary>
public class GetLeadSheetsByStatusHandler : IRequestHandler<GetLeadSheetsByStatusQuery, IEnumerable<LeadSheetDto>>
{
    private readonly ILeadSheetRepository _repository;
    private readonly ILogger<GetLeadSheetsByStatusHandler> _logger;

    public GetLeadSheetsByStatusHandler(ILeadSheetRepository repository, ILogger<GetLeadSheetsByStatusHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IEnumerable<LeadSheetDto>> Handle(GetLeadSheetsByStatusQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Retrieving leadsheets with status {Status}, page {PageNumber}, size {PageSize}",
            request.Status, request.PageNumber, request.PageSize);

        try
        {
            var leadSheets = await _repository.GetByStatusAsync(request.Status, request.PageNumber, request.PageSize, cancellationToken);
            var result = leadSheets.Select(LeadSheetMapper.ToDto);

            _logger.LogInformation("Successfully retrieved {Count} leadsheets with status {Status}",
                result.Count(), request.Status);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving leadsheets with status {Status}", request.Status);
            throw;
        }
    }
}