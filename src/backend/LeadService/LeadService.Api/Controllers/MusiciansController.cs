using LeadService.Application.DTOs;
using LeadService.Application.Features.Musicians.Queries;
using LeadService.Application.Features.ReferenceData.Commands.CreateMusician;
using LeadService.Application.Features.ReferenceData.Commands.DeleteMusician;
using LeadService.Application.Features.ReferenceData.Commands.UpdateMusician;
using LeadService.Application.Features.ReferenceData.Queries.GetMusicianById;
using LeadService.Application.Features.ReferenceData.Queries.GetMusicians;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeadService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[ApiExplorerSettings(GroupName = "referencedata")]
public class MusiciansController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<MusiciansController> _logger;

    public MusiciansController(IMediator mediator, ILogger<MusiciansController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get all musicians (composers/arrangers/producers)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<MusicianDto>>> GetMusicians([FromQuery] bool includeInactive = false)
    {
        try
        {
            var musicians = await _mediator.Send(new GetMusiciansQuery { IncludeInactive = includeInactive });
            return Ok(musicians);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving musicians");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get musician by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MusicianDto>> GetMusician(Guid id)
    {
        try
        {
            var musician = await _mediator.Send(new GetMusicianByIdQuery { Id = id });
            if (musician == null)
                return NotFound($"Musician with ID {id} not found");

            return Ok(musician);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving musician {MusicianId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Search musicians by name
    /// </summary>
    [HttpGet("search")]
    public async Task<ActionResult<List<MusicianDto>>> SearchMusicians([FromQuery] string query)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(query))
                return BadRequest("Search query cannot be empty");

            var musicians = await _mediator.Send(new SearchMusiciansQuery(query));
            return Ok(musicians);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching musicians with query {Query}", query);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get composers only
    /// </summary>
    //[HttpGet("composers")]
    //public async Task<ActionResult<List<MusicianDto>>> GetComposers()
    //{
    //    try
    //    {
    //        var composers = await _mediator.Send(new GetComposersQuery());
    //        return Ok(composers);
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError(ex, "Error retrieving composers");
    //        return StatusCode(500, "Internal server error");
    //    }
    //}

    ///// <summary>
    ///// Get producers only
    ///// </summary>
    //[HttpGet("producers")]
    //public async Task<ActionResult<List<MusicianDto>>> GetProducers()
    //{
    //    try
    //    {
    //        var producers = await _mediator.Send(new GetProducersQuery());
    //        return Ok(producers);
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError(ex, "Error retrieving producers");
    //        return StatusCode(500, "Internal server error");
    //    }
    //}

    /// <summary>
    /// Get musicians by birth year range
    /// </summary>
    //[HttpGet("by-birth-year")]
    //public async Task<ActionResult<List<MusicianDto>>> GetMusiciansByBirthYear(
    //    [FromQuery] int? fromYear,
    //    [FromQuery] int? toYear)
    //{
    //    try
    //    {
    //        var musicians = await _mediator.Send(new GetMusiciansByBirthYearQuery
    //        {
    //            FromYear = fromYear,
    //            ToYear = toYear
    //        });
    //        return Ok(musicians);
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError(ex, "Error retrieving musicians by birth year range {FromYear}-{ToYear}", fromYear, toYear);
    //        return StatusCode(500, "Internal server error");
    //    }
    //}

    /// <summary>
    /// Create a new musician (Admin only)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,SystemAdmin")]
    public async Task<ActionResult<MusicianDto>> CreateMusician([FromBody] CreateMusicianCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetMusician), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating musician");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Update an existing musician (Admin only)
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,SystemAdmin")]
    public async Task<ActionResult<MusicianDto>> UpdateMusician(Guid id, [FromBody] UpdateMusicianCommand command)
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
            _logger.LogWarning(ex, "Invalid request for updating musician {MusicianId}", id);
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating musician {MusicianId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Activate/Deactivate a musician (Admin only)
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Admin,SystemAdmin")]
    public async Task<IActionResult> UpdateMusicianStatus(Guid id, [FromBody] UpdateMusicianStatusCommand command)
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
            _logger.LogWarning(ex, "Invalid request for updating musician status {MusicianId}", id);
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating musician status {MusicianId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Delete a musician (SystemAdmin only)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SystemAdmin")]
    public async Task<IActionResult> DeleteMusician(Guid id)
    {
        try
        {
            var result = await _mediator.Send(new DeleteMusicianCommand { Id = id });
            if (!result)
                return NotFound($"Musician with ID {id} not found");

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot delete musician {MusicianId}", id);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting musician {MusicianId}", id);
            return StatusCode(500, "Internal server error");
        }
    }
}