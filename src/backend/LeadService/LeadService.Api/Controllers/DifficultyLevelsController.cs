using LeadService.Application.DTOs;
using LeadService.Application.Features.ReferenceData.Queries.GetDifficultyLevels;

using MediatR;

using Microsoft.AspNetCore.Mvc;

namespace LeadService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[ApiExplorerSettings(GroupName = "referencedata")]
public class DifficultyLevelsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<DifficultyLevelsController> _logger;

    public DifficultyLevelsController(IMediator mediator, ILogger<DifficultyLevelsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get all difficulty levels
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<DifficultyLevelDto>>> GetDifficultyLevels([FromQuery] bool includeInactive = false)
    {
        try
        {
            var difficultyLevels = await _mediator.Send(new GetDifficultyLevelsQuery { IncludeInactive = includeInactive });
            return Ok(difficultyLevels);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving difficulty levels");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get difficulty level by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DifficultyLevelDto>> GetDifficultyLevel(Guid id)
    {
        try
        {
            var difficultyLevels = await _mediator.Send(new GetDifficultyLevelsQuery { IncludeInactive = true });
            var difficultyLevel = difficultyLevels.FirstOrDefault(dl => dl.Id == id);
            
            if (difficultyLevel == null)
                return NotFound($"Difficulty level with ID {id} not found");

            return Ok(difficultyLevel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving difficulty level {DifficultyLevelId}", id);
            return StatusCode(500, "Internal server error");
        }
    }
}