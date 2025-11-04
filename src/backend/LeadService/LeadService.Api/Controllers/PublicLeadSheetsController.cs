using LeadService.Application.Common;
using LeadService.Application.DTOs;
using LeadService.Application.Features.LeadSheets.Queries.GetLeadSheet;
using LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetsWithFilters;
using LeadService.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LeadService.Api.Controllers;

/// <summary>
/// Public API controller for leadsheet catalog and browsing.
/// No authentication required - accessible to anonymous users.
/// </summary>
[Route("api/public/leadsheets")]
[ApiController]
[ApiExplorerSettings(GroupName = "public")]
public class PublicLeadSheetsController(IMediator mediator, ILogger<PublicLeadSheetsController> logger) : ControllerBase
{
    private readonly IMediator _mediator = mediator;
    private readonly ILogger<PublicLeadSheetsController> _logger = logger;

    /// <summary>
    /// Browse published leadsheets with advanced filtering and pagination
    /// </summary>
    /// <param name="page">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 20, max: 50)</param>
    /// <param name="search">Search term for title, composer, or description</param>
    /// <param name="genre">Filter by genre name</param>
    /// <param name="composer">Filter by composer name</param>
    /// <param name="difficulty">Filter by difficulty level</param>
    /// <param name="minPrice">Minimum price filter</param>
    /// <param name="maxPrice">Maximum price filter</param>
    /// <param name="sortBy">Sort by: title, composer, price, rating, newest (default: newest)</param>
    /// <param name="sortOrder">Sort order: asc, desc (default: desc)</param>
    /// <returns>Paginated list of published leadsheets</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PaginatedResult<LeadSheetDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedResult<LeadSheetDto>>> GetPublicCatalog(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? genre = null,
        [FromQuery] string? composer = null,
        [FromQuery] DifficultyLevel? difficulty = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] string sortBy = "newest",
        [FromQuery] string sortOrder = "desc")
    {
        _logger.LogInformation("Getting public leadsheet catalog: page={Page}, pageSize={PageSize}, search={Search}, genre={Genre}", 
            page, pageSize, search, genre);

        // Validate parameters
        if (page < 1)
        {
            return BadRequest("Page number must be 1 or greater");
        }

        if (pageSize < 1 || pageSize > 50)
        {
            return BadRequest("Page size must be between 1 and 50");
        }

        if (minPrice.HasValue && minPrice < 0)
        {
            return BadRequest("Minimum price cannot be negative");
        }

        if (maxPrice.HasValue && maxPrice < 0)
        {
            return BadRequest("Maximum price cannot be negative");
        }

        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
        {
            return BadRequest("Minimum price cannot be greater than maximum price");
        }

        try
        {
            var query = new GetLeadSheetsWithFiltersQuery(
                UserId: null, // No user filter for public catalog
                Status: null, // Will be filtered by PublishedOnly
                PublishedOnly: true, // Only show published leadsheets
                SearchTerm: search,
                Genre: genre,
                Composer: composer,
                MinPrice: minPrice,
                MaxPrice: maxPrice,
                Difficulty: difficulty,
                PageNumber: page,
                PageSize: pageSize
            );

            var result = await _mediator.Send(query);

            // Apply sorting if needed (could be enhanced in the query handler)
            var sortedItems = ApplySorting(result.Items, sortBy, sortOrder);
            
            var sortedResult = new PaginatedResult<LeadSheetDto>
            {
                Items = sortedItems,
                TotalCount = result.TotalCount,
                PageNumber = result.PageNumber,
                PageSize = result.PageSize
            };

            _logger.LogInformation("Successfully retrieved {Count} published leadsheets (total: {TotalCount})", 
                sortedResult.Items.Count(), sortedResult.TotalCount);

            return Ok(sortedResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving public leadsheet catalog");
            return StatusCode(500, "An error occurred while retrieving the leadsheet catalog");
        }
    }

    /// <summary>
    /// Get detailed information about a specific published leadsheet
    /// </summary>
    /// <param name="id">Leadsheet ID</param>
    /// <returns>Detailed leadsheet information</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadSheetDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LeadSheetDto>> GetPublicLeadSheet(Guid id)
    {
        _logger.LogInformation("Getting public leadsheet details for ID: {LeadSheetId}", id);

        try
        {
            var query = new GetLeadSheetQuery(id);
            var leadSheet = await _mediator.Send(query);

            if (leadSheet == null)
            {
                _logger.LogWarning("Leadsheet not found: {LeadSheetId}", id);
                return NotFound($"Leadsheet with ID {id} was not found");
            }

            // Only allow access to published leadsheets
            if (leadSheet.Status != LeadSheetStatus.Published)
            {
                _logger.LogWarning("Attempted to access non-published leadsheet: {LeadSheetId}, Status: {Status}", 
                    id, leadSheet.Status);
                return Forbid("This leadsheet is not available for public viewing");
            }

            _logger.LogInformation("Successfully retrieved public leadsheet: {LeadSheetId}", id);
            return Ok(leadSheet);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving public leadsheet: {LeadSheetId}", id);
            return StatusCode(500, "An error occurred while retrieving the leadsheet details");
        }
    }

    /// <summary>
    /// Search published leadsheets with enhanced search capabilities
    /// </summary>
    /// <param name="query">Search query</param>
    /// <param name="page">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 20, max: 50)</param>
    /// <param name="filters">Additional filters (genre, difficulty, price)</param>
    /// <returns>Search results with pagination</returns>
    [HttpGet("search")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PaginatedResult<LeadSheetDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedResult<LeadSheetDto>>> SearchPublicLeadSheets(
        [FromQuery] string query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? genre = null,
        [FromQuery] DifficultyLevel? difficulty = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null)
    {
        _logger.LogInformation("Searching public leadsheets: query={Query}, page={Page}, pageSize={PageSize}", 
            query, page, pageSize);

        if (string.IsNullOrWhiteSpace(query))
        {
            return BadRequest("Search query cannot be empty");
        }

        if (query.Length < 2)
        {
            return BadRequest("Search query must be at least 2 characters long");
        }

        if (page < 1 || pageSize < 1 || pageSize > 50)
        {
            return BadRequest("Invalid pagination parameters");
        }

        try
        {
            var searchQuery = new GetLeadSheetsWithFiltersQuery(
                UserId: null,
                Status: null,
                PublishedOnly: true,
                SearchTerm: query,
                Genre: genre,
                Composer: null,
                MinPrice: minPrice,
                MaxPrice: maxPrice,
                Difficulty: difficulty,
                PageNumber: page,
                PageSize: pageSize
            );

            var result = await _mediator.Send(searchQuery);

            _logger.LogInformation("Search completed: found {Count} results (total: {TotalCount}) for query: {Query}", 
                result.Items.Count(), result.TotalCount, query);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching public leadsheets with query: {Query}", query);
            return StatusCode(500, "An error occurred while searching leadsheets");
        }
    }

    /// <summary>
    /// Get available genres for filtering (public endpoint)
    /// </summary>
    /// <returns>List of available genres in published leadsheets</returns>
    [HttpGet("genres")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<string>))]
    public async Task<ActionResult<IEnumerable<string>>> GetAvailableGenres()
    {
        _logger.LogInformation("Getting available genres for public catalog");

        try
        {
            // Get all published leadsheets to extract unique genres
            var query = new GetLeadSheetsWithFiltersQuery(
                PublishedOnly: true,
                PageNumber: 1,
                PageSize: 1000 // Large page size to get all published leadsheets
            );

            var result = await _mediator.Send(query);
            
            var genres = result.Items
                .Where(ls => !string.IsNullOrEmpty(ls.GenreName))
                .Select(ls => ls.GenreName!)
                .Distinct()
                .OrderBy(g => g)
                .ToList();

            _logger.LogInformation("Found {Count} unique genres in published leadsheets", genres.Count);
            return Ok(genres);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving available genres");
            return StatusCode(500, "An error occurred while retrieving available genres");
        }
    }

    /// <summary>
    /// Get featured/recommended leadsheets for the homepage
    /// </summary>
    /// <param name="count">Number of featured leadsheets to return (default: 6, max: 12)</param>
    /// <returns>List of featured leadsheets</returns>
    [HttpGet("featured")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<LeadSheetDto>))]
    public async Task<ActionResult<IEnumerable<LeadSheetDto>>> GetFeaturedLeadSheets([FromQuery] int count = 6)
    {
        _logger.LogInformation("Getting featured leadsheets: count={Count}", count);

        if (count < 1 || count > 12)
        {
            return BadRequest("Count must be between 1 and 12");
        }

        try
        {
            // Get highest-rated published leadsheets
            var query = new GetLeadSheetsWithFiltersQuery(
                PublishedOnly: true,
                PageNumber: 1,
                PageSize: count
            );

            var result = await _mediator.Send(query);

            // Sort by rating and download count for featured selection
            var featuredItems = result.Items
                .OrderByDescending(ls => ls.AverageRating)
                .ThenByDescending(ls => ls.DownloadCount)
                .Take(count);

            _logger.LogInformation("Successfully retrieved {Count} featured leadsheets", featuredItems.Count());
            return Ok(featuredItems);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving featured leadsheets");
            return StatusCode(500, "An error occurred while retrieving featured leadsheets");
        }
    }

    /// <summary>
    /// Apply sorting to leadsheet results
    /// </summary>
    private static IEnumerable<LeadSheetDto> ApplySorting(IEnumerable<LeadSheetDto> items, string sortBy, string sortOrder)
    {
        var isDescending = sortOrder.Equals("desc", StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLower() switch
        {
            "title" => isDescending 
                ? items.OrderByDescending(x => x.Title)
                : items.OrderBy(x => x.Title),
            "composer" => isDescending
                ? items.OrderByDescending(x => x.ComposerName)
                : items.OrderBy(x => x.ComposerName),
            "price" => isDescending
                ? items.OrderByDescending(x => x.Price)
                : items.OrderBy(x => x.Price),
            "rating" => isDescending
                ? items.OrderByDescending(x => x.AverageRating)
                : items.OrderBy(x => x.AverageRating),
            "newest" or _ => isDescending
                ? items.OrderByDescending(x => x.CreatedAt)
                : items.OrderBy(x => x.CreatedAt)
        };
    }
}