using LeadService.Application.DTOs;
using LeadService.Application.Features.ReferenceData.Commands.CreateMusicalKey;
using LeadService.Application.Features.ReferenceData.Commands.DeleteMusicalKey;
using LeadService.Application.Features.ReferenceData.Commands.UpdateMusicalKey;
using LeadService.Application.Features.ReferenceData.Queries.GetMusicalKeys;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeadService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[ApiExplorerSettings(GroupName = "referencedata")]
public class MusicalKeysController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<MusicalKeysController> _logger;

    public MusicalKeysController(IMediator mediator, ILogger<MusicalKeysController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get all musical keys
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<MusicalKeyDto>>> GetMusicalKeys([FromQuery] bool includeInactive = false)
    {
        try
        {
            var keys = await _mediator.Send(new GetMusicalKeysQuery { IncludeInactive = includeInactive });
            return Ok(keys);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving musical keys");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get musical key by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MusicalKeyDto>> GetMusicalKey(Guid id)
    {
        try
        {
            var key = await _mediator.Send(new GetMusicalKeyByIdQuery { Id = id });
            if (key == null)
                return NotFound($"Musical key with ID {id} not found");

            return Ok(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving musical key {KeyId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get musical keys by mode (Major/Minor)
    /// </summary>
    [HttpGet("by-mode/{mode}")]
    public async Task<ActionResult<List<MusicalKeyDto>>> GetMusicalKeysByMode(string mode)
    {
        try
        {
            var keys = await _mediator.Send(new GetMusicalKeysByModeQuery { Mode = mode });
            return Ok(keys);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving musical keys by mode {Mode}", mode);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Create a new musical key (Admin only)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,SystemAdmin")]
    public async Task<ActionResult<MusicalKeyDto>> CreateMusicalKey([FromBody] CreateMusicalKeyCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetMusicalKey), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating musical key");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Update an existing musical key (Admin only)
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,SystemAdmin")]
    public async Task<ActionResult<MusicalKeyDto>> UpdateMusicalKey(Guid id, [FromBody] UpdateMusicalKeyCommand command)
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
            _logger.LogWarning(ex, "Invalid request for updating musical key {KeyId}", id);
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating musical key {KeyId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Activate/Deactivate a musical key (Admin only)
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Admin,SystemAdmin")]
    public async Task<IActionResult> UpdateMusicalKeyStatus(Guid id, [FromBody] UpdateMusicalKeyStatusCommand command)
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
            _logger.LogWarning(ex, "Invalid request for updating musical key status {KeyId}", id);
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating musical key status {KeyId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Delete a musical key (SystemAdmin only)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SystemAdmin")]
    public async Task<IActionResult> DeleteMusicalKey(Guid id)
    {
        try
        {
            var result = await _mediator.Send(new DeleteMusicalKeyCommand { Id = id });
            if (!result)
                return NotFound($"Musical key with ID {id} not found");

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot delete musical key {KeyId}", id);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting musical key {KeyId}", id);
            return StatusCode(500, "Internal server error");
        }
    }
}