using LeadService.Application.DTOs;
using LeadService.Application.Common;
using LeadService.Application.Mappers;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;

#pragma warning disable CS8602 // Dereference of a possibly null reference - null checks are present in LINQ expressions
namespace LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetsWithFilters;

/// <summary>
/// Handler for advanced leadsheet filtering with pagination
/// </summary>
public class GetLeadSheetsWithFiltersHandler : IRequestHandler<GetLeadSheetsWithFiltersQuery, PaginatedResult<LeadSheetDto>>
{
    private readonly ILeadSheetRepository _repository;
    private readonly ILogger<GetLeadSheetsWithFiltersHandler> _logger;

    public GetLeadSheetsWithFiltersHandler(ILeadSheetRepository repository, ILogger<GetLeadSheetsWithFiltersHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<PaginatedResult<LeadSheetDto>> Handle(GetLeadSheetsWithFiltersQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Retrieving leadsheets with filters: UserId={UserId}, Status={Status}, Published={PublishedOnly}, Search={SearchTerm}",
            request.UserId, request.Status, request.PublishedOnly, request.SearchTerm);

        try
        {
            IEnumerable<LeadSheet> leadSheets;
            int totalCount;

            // Determine base query
            if (request.UserId.HasValue)
            {
                // User-specific query
                if (request.Status.HasValue)
                {
                    var statusLeadSheets = await _repository.GetByStatusAsync(request.Status.Value, request.PageNumber, request.PageSize, cancellationToken);
                    leadSheets = statusLeadSheets.Where(x => x.CreatedBy == request.UserId.Value);
                    totalCount = await _repository.CountByStatusAsync(request.Status.Value, cancellationToken);
                }
                else
                {
                    leadSheets = await _repository.GetByCreatedByPaginatedAsync(request.UserId.Value, request.PageNumber, request.PageSize, cancellationToken);
                    totalCount = await _repository.CountByCreatedByAsync(request.UserId.Value, cancellationToken);
                }
            }
            else if (request.Status.HasValue)
            {
                // Status-specific query
                leadSheets = await _repository.GetByStatusAsync(request.Status.Value, request.PageNumber, request.PageSize, cancellationToken);
                totalCount = await _repository.CountByStatusAsync(request.Status.Value, cancellationToken);
            }
            else if (request.PublishedOnly == true)
            {
                // Published only
                leadSheets = await _repository.GetPublishedAsync(request.PageNumber, request.PageSize, cancellationToken);
                totalCount = await _repository.CountPublishedAsync(cancellationToken);
            }
            else if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                // Search query
                leadSheets = await _repository.SearchAsync(request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
                totalCount = await _repository.CountAsync(cancellationToken); // Approximate for search
            }
            else
            {
                // All leadsheets
                leadSheets = await _repository.GetAllPaginatedAsync(request.PageNumber, request.PageSize, cancellationToken);
                totalCount = await _repository.CountAsync(cancellationToken);
            }

            // Apply additional filters in memory (for complex filtering)
            if (!string.IsNullOrWhiteSpace(request.Composer))
            {
                leadSheets = leadSheets.Where(x => 
                    x.People.Any(p => p.Person != null && p.Person.Name.Contains(request.Composer, StringComparison.OrdinalIgnoreCase)));
            }

            if (!string.IsNullOrWhiteSpace(request.Genre))
            {
                leadSheets = leadSheets.Where(x => 
                    x.Genres.Any(g => g.Genre != null && g.Genre.Name.Contains(request.Genre, StringComparison.OrdinalIgnoreCase)));
            }

            if (request.MinPrice.HasValue)
            {
                leadSheets = leadSheets.Where(x => x.Pricing.BasePrice >= request.MinPrice.Value);
            }

            if (request.MaxPrice.HasValue)
            {
                leadSheets = leadSheets.Where(x => x.Pricing.BasePrice <= request.MaxPrice.Value);
            }

            if (request.Difficulty.HasValue)
            {
                leadSheets = leadSheets.Where(x => x.Difficulty == request.Difficulty.Value);
            }

            var items = leadSheets.Select(LeadSheetMapper.ToDto);

            var result = new PaginatedResult<LeadSheetDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };

            _logger.LogInformation("Successfully retrieved {Count} leadsheets (total: {TotalCount}) with filters",
                items.Count(), totalCount);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving leadsheets with filters");
            throw;
        }
    }
}