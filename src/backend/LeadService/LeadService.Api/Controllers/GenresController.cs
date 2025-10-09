using LeadService.Application.DTOs;
using LeadService.Application.Features.ReferenceData.Commands.CreateGenre;
using LeadService.Application.Features.ReferenceData.Commands.DeleteGenre;
using LeadService.Application.Features.ReferenceData.Commands.UpdateGenre;
using LeadService.Application.Features.ReferenceData.Queries.GetGenreById;
using LeadService.Application.Features.ReferenceData.Queries.GetGenres;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeadService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[ApiExplorerSettings(GroupName = "referencedata")]
public class GenresController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<GenresController> _logger;

    public GenresController(IMediator mediator, ILogger<GenresController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get all genres
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<GenreDto>>> GetGenres([FromQuery] bool includeInactive = false)
    {
        try
        {
            var genres = await _mediator.Send(new GetGenresQuery { IncludeInactive = includeInactive });
            return Ok(genres);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving genres");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get genre by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GenreDto>> GetGenre(Guid id)
    {
        try
        {
            var genre = await _mediator.Send(new GetGenreByIdQuery { Id = id });
            if (genre == null)
                return NotFound($"Genre with ID {id} not found");

            return Ok(genre);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving genre {GenreId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Create a new genre (Admin only)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,SystemAdmin")]
    public async Task<ActionResult<GenreDto>> CreateGenre([FromBody] CreateGenreCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetGenre), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating genre");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Update an existing genre (Admin only)
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,SystemAdmin")]
    public async Task<ActionResult<GenreDto>> UpdateGenre(Guid id, [FromBody] UpdateGenreCommand command)
    {
        try
        {
            if (id != command.Id)
                return BadRequest("ID in URL does not match ID in request body");

            var result = await _mediator.Send(command);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request for updating genre {GenreId}", id);
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating genre {GenreId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Activate/Deactivate a genre (Admin only)
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Admin,SystemAdmin")]
    public async Task<IActionResult> UpdateGenreStatus(Guid id, [FromBody] UpdateGenreStatusCommand command)
    {
        try
        {
            if (id != command.Id)
                return BadRequest("ID in URL does not match ID in request body");

            await _mediator.Send(command);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request for updating genre status {GenreId}", id);
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating genre status {GenreId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Delete a genre (SystemAdmin only)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SystemAdmin")]
    public async Task<IActionResult> DeleteGenre(Guid id)
    {
        try
        {
            var result = await _mediator.Send(new DeleteGenreCommand { Id = id });
            if (!result)
                return NotFound($"Genre with ID {id} not found");

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot delete genre {GenreId}", id);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting genre {GenreId}", id);
            return StatusCode(500, "Internal server error");
        }
    }
}