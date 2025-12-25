using System.Security.Claims;

using LeadService.Application.Common;
using LeadService.Application.DTOs;
using LeadService.Application.Features.LeadSheets.Commands.CreateDraftLeadSheet;
using LeadService.Application.Features.LeadSheets.Commands.CreateLeadSheet;
using LeadService.Application.Features.LeadSheets.Commands.CreateLeadSheetWithUpload;
using LeadService.Application.Features.LeadSheets.Commands.DeleteLeadSheet;
using LeadService.Application.Features.LeadSheets.Commands.PublishLeadSheet;
using LeadService.Application.Features.LeadSheets.Commands.UpdateLeadSheet;
using LeadService.Application.Features.LeadSheets.Queries.GetLeadSheet;
using LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetFileInfo;
using LeadService.Application.Features.LeadSheets.Queries.GetLeadSheetsPaginated;
using LeadService.Application.Features.LeadSheets.Queries.GetMyLeadSheets;
using LeadService.Domain.Enums;
using LeadService.Domain.Exceptions;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeadService.Api.Controllers;

[Route("api/leadsheets")]
[ApiController]
[ApiExplorerSettings(GroupName = "leadsheets")]
[Authorize] // Require authentication for all endpoints
public class LeadSheetsController(IMediator mediator, ILogger<LeadSheetsController> logger) : ControllerBase
{
    private readonly IMediator _mediator = mediator;
    private readonly ILogger<LeadSheetsController> _logger = logger;

    /// <summary>
    /// Get all leadsheets with pagination and filtering
    /// </summary>
    /// <param name="page">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 20, max: 100)</param>
    /// <param name="search">Search term for title/composer</param>
    /// <param name="genre">Filter by genre</param>
    /// <param name="difficulty">Filter by difficulty level</param>
    /// <param name="minPrice">Minimum price filter</param>
    /// <param name="maxPrice">Maximum price filter</param>
    /// <param name="isPublished">Filter by published status</param>
    /// <returns>Paginated list of leadsheets</returns>
    [HttpGet]
    [AllowAnonymous] // Allow anonymous access for browsing
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<LeadSheetDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<LeadSheetDto>>> GetLeadSheets(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] Genre? genre = null,
        [FromQuery] DifficultyLevel? difficulty = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] bool? isPublished = true)
    {
        try
        {
            // Validate pagination parameters
            if (page < 1)
                page = 1;
            if (pageSize < 1)
                pageSize = 20;
            if (pageSize > 100)
                pageSize = 100;

            var query = new GetLeadSheetsPaginatedQuery(
                page,
                pageSize,
                isPublished ?? true);

            var result = await _mediator.Send(query);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving leadsheets");
            return StatusCode(500, "An error occurred while retrieving leadsheets");
        }
    }

    /// <summary>
    /// Get a specific leadsheet by ID
    /// </summary>
    /// <param name="id">Leadsheet ID</param>
    /// <returns>Leadsheet details</returns>
    [HttpGet("{id:guid}")]
    [AllowAnonymous] // Allow anonymous access for viewing
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadSheetDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LeadSheetDto>> GetLeadSheet(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            var query = new GetLeadSheetQuery(id);
            var result = await _mediator.Send(query);

            if (result == null)
            {
                return NotFound($"Leadsheet with ID {id} not found");
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving leadsheet {LeadSheetId}", id);
            return StatusCode(500, "An error occurred while retrieving the leadsheet");
        }
    }

    /// <summary>
    /// Create a new leadsheet
    /// </summary>
    /// <param name="dto">Leadsheet creation data</param>
    /// <returns>Created leadsheet</returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(LeadSheetDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LeadSheetDto>> CreateLeadSheet([FromBody] CreateLeadSheetDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            var command = new CreateLeadSheetCommand(
                dto.Title,
                dto.ComposerId,
                dto.ArrangerId,
                dto.LyricistId,
                dto.GenreId,
                dto.MusicalKeyId,
                dto.Difficulty,
                dto.Tempo,
                dto.TimeSignature,
                dto.DurationSeconds,
                dto.Description,
                dto.ChordProgression,
                dto.Form,
                dto.Price,
                dto.Currency,
                dto.LicenseType,
                userId);

            var result = await _mediator.Send(command);

            _logger.LogInformation("Created leadsheet {Title} by user {UserId}", dto.Title, userId);

            return CreatedAtAction(
                nameof(GetLeadSheet),
                new { id = result.Id },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating leadsheet");
            return StatusCode(500, "An error occurred while creating the leadsheet");
        }
    }

    /// <summary>
    /// Create a new leadsheet in Draft status (Microservices Workflow)
    /// This creates only the metadata - files are uploaded separately through FileStorageService
    /// </summary>
    /// <param name="dto">Draft leadsheet creation data</param>
    /// <returns>Created draft leadsheet with guidance for file upload workflow</returns>
    [HttpPost("draft")]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(CreateDraftLeadSheetResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CreateDraftLeadSheetResponse>> CreateDraftLeadSheet([FromBody] CreateDraftLeadSheetDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            var command = new CreateDraftLeadSheetCommand
            {
                Title = dto.Title,
                ComposerId = dto.ComposerId,
                ArrangerId = dto.ArrangerId,
                LyricistId = dto.LyricistId,
                GenreId = dto.GenreId,
                MusicalKeyId = dto.MusicalKeyId,
                Difficulty = dto.Difficulty,
                Tempo = dto.Tempo,
                TimeSignature = dto.TimeSignature,
                DurationSeconds = dto.DurationSeconds,
                Description = dto.Description,
                ChordProgression = dto.ChordProgression,
                Form = dto.Form,
                Price = dto.Price,
                Currency = dto.Currency,
                LicenseType = dto.LicenseType,
                Copyright = dto.Copyright,
                Publisher = dto.Publisher,
                CreatedBy = userId
            };

            var result = await _mediator.Send(command);

            _logger.LogInformation("Created Draft LeadSheet {Title} by user {UserId}. ID: {LeadSheetId}, Status: {Status}",
                dto.Title, userId, result.Id, result.Status);

            return CreatedAtAction(
                nameof(GetLeadSheet),
                new { id = result.Id },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating draft leadsheet");
            return StatusCode(500, "An error occurred while creating the draft leadsheet");
        }
    }

    /// <summary>
    /// Create a new leadsheet with file upload URLs (Draft workflow)
    /// </summary>
    /// <param name="dto">Leadsheet creation data</param>
    /// <returns>Created leadsheet with upload URLs for direct MinIO uploads</returns>
    [HttpPost("with-upload")]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(CreateLeadSheetWithUploadResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CreateLeadSheetWithUploadResponse>> CreateLeadSheetWithUpload([FromBody] CreateLeadSheetDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            var command = new CreateLeadSheetWithUploadCommand
            {
                Title = dto.Title,
                ComposerId = dto.ComposerId,
                ArrangerId = dto.ArrangerId,
                LyricistId = dto.LyricistId,
                GenreId = dto.GenreId,
                MusicalKeyId = dto.MusicalKeyId,
                Difficulty = dto.Difficulty,
                Tempo = dto.Tempo,
                TimeSignature = dto.TimeSignature,
                DurationSeconds = dto.DurationSeconds,
                Description = dto.Description,
                ChordProgression = dto.ChordProgression,
                Form = dto.Form,
                Price = dto.Price,
                Currency = dto.Currency,
                LicenseType = dto.LicenseType,
                CreatedBy = userId,
                RequireMainFile = true,
                AllowAudioPreview = true,
                AllowThumbnail = true
            };

            var result = await _mediator.Send(command);

            _logger.LogInformation("Created leadsheet with upload URLs: {Title} by user {UserId}. Status: {Status}",
                dto.Title, userId, result.LeadSheet.Status);

            return CreatedAtAction(
                nameof(GetLeadSheet),
                new { id = result.LeadSheet.Id },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating leadsheet with upload URLs");
            return StatusCode(500, "An error occurred while creating the leadsheet");
        }
    }

    /// <summary>
    /// Get file upload status for a leadsheet
    /// </summary>
    /// <param name="id">Leadsheet ID</param>
    /// <returns>File upload status and information</returns>
    [HttpGet("{id:guid}/files")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadSheetFilesStatusDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LeadSheetFilesStatusDto>> GetLeadSheetFiles(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            var query = new GetLeadSheetQuery(id);
            var leadSheet = await _mediator.Send(query);

            if (leadSheet == null)
            {
                return NotFound($"Leadsheet with ID {id} not found");
            }

            // Check ownership for private access
            if (leadSheet.CreatedBy != userId)
            {
                return Forbid("You don't have permission to view this leadsheet's files");
            }

            // Create file status response
            var response = new LeadSheetFilesStatusDto
            {
                LeadSheetId = id,
                Status = leadSheet.Status.ToString(),
                HasMainFile = !string.IsNullOrEmpty(leadSheet.MainFileUrl),
                HasAudioPreview = !string.IsNullOrEmpty(leadSheet.AudioPreviewUrl),
                HasThumbnail = !string.IsNullOrEmpty(leadSheet.ThumbnailUrl),
                CanTransitionToReady = leadSheet.Status == LeadSheetStatus.Draft && !string.IsNullOrEmpty(leadSheet.MainFileUrl),
                CanPublish = leadSheet.Status == LeadSheetStatus.Ready,
                LastUpdated = leadSheet.UpdatedAt
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving file status for leadsheet {LeadSheetId}", id);
            return StatusCode(500, "An error occurred while retrieving file status");
        }
    }

    /// <summary>
    /// Update an existing leadsheet
    /// </summary>
    /// <param name="id">Leadsheet ID</param>
    /// <param name="dto">Updated leadsheet data</param>
    /// <returns>Updated leadsheet</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadSheetDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeadSheetDto>> UpdateLeadSheet(Guid id, [FromBody] UpdateLeadSheetDto dto)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            var command = new UpdateLeadSheetCommand(
                id,
                dto.Title,
                dto.ComposerId,
                dto.ArrangerId,
                dto.LyricistId,
                dto.GenreId,
                dto.MusicalKeyId,
                dto.Difficulty,
                dto.Tempo,
                dto.TimeSignature,
                dto.DurationSeconds,
                dto.Description,
                dto.ChordProgression,
                dto.Form,
                dto.Price,
                dto.Currency,
                dto.LicenseType);

            var result = await _mediator.Send(command);

            _logger.LogInformation("Updated leadsheet {LeadSheetId} by user {UserId}", id, userId);

            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid("You don't have permission to update this leadsheet");
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating leadsheet {LeadSheetId}", id);
            return StatusCode(500, "An error occurred while updating the leadsheet");
        }
    }

    /// <summary>
    /// Delete a leadsheet
    /// </summary>
    /// <param name="id">Leadsheet ID</param>
    /// <returns>Success confirmation</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteLeadSheet(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            var command = new DeleteLeadSheetCommand(id);
            await _mediator.Send(command);

            _logger.LogInformation("Deleted leadsheet {LeadSheetId} by user {UserId}", id, userId);

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid("You don't have permission to delete this leadsheet");
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting leadsheet {LeadSheetId}", id);
            return StatusCode(500, "An error occurred while deleting the leadsheet");
        }
    }

    /// <summary>
    /// Get leadsheets by current user
    /// </summary>
    /// <param name="page">Page number</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>User's leadsheets</returns>
    [HttpGet("my")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PaginatedResult<LeadSheetDto>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PaginatedResult<LeadSheetDto>>> GetMyLeadSheets(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            // Validate pagination parameters
            if (page < 1)
                page = 1;
            if (pageSize < 1)
                pageSize = 20;
            if (pageSize > 100)
                pageSize = 100;

            var query = new GetMyLeadSheetsQuery(
                userId,
                page,
                pageSize);

            var result = await _mediator.Send(query);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving user's leadsheets");
            return StatusCode(500, "An error occurred while retrieving your leadsheets");
        }
    }

    /// <summary>
    /// Toggle publish status of a leadsheet
    /// </summary>
    /// <param name="id">Leadsheet ID</param>
    /// <param name="publish">Whether to publish or unpublish</param>
    /// <returns>Updated leadsheet</returns>
    [HttpPatch("{id:guid}/publish")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadSheetDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeadSheetDto>> TogglePublish(Guid id, [FromQuery] bool publish = true)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            // Get current leadsheet to check ownership
            var getQuery = new GetLeadSheetQuery(id);
            var currentLeadSheet = await _mediator.Send(getQuery);

            if (currentLeadSheet == null)
            {
                return NotFound($"Leadsheet with ID {id} not found");
            }

            // Check ownership
            if (currentLeadSheet.CreatedBy != userId)
            {
                return Forbid("You don't have permission to modify this leadsheet");
            }

            // Use the new PublishLeadSheetCommand
            var publishCommand = new PublishLeadSheetCommand(id, publish);
            var result = await _mediator.Send(publishCommand);

            _logger.LogInformation("Toggled publish status for leadsheet {LeadSheetId} to {PublishStatus} by user {UserId}",
                id, publish, userId);

            return Ok(result);
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex, "Domain validation failed while toggling publish status for leadsheet {LeadSheetId}: {Message}",
                id, ex.Message);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling publish status for leadsheet {LeadSheetId}", id);
            return StatusCode(500, "An error occurred while updating the publish status");
        }
    }

    /// <summary>
    /// Transition leadsheet status (Draft → Ready → Published)
    /// </summary>
    /// <param name="id">Leadsheet ID</param>
    /// <param name="targetStatus">Target status to transition to</param>
    /// <returns>Updated leadsheet</returns>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadSheetDto))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeadSheetDto>> TransitionStatus(Guid id, [FromQuery] string targetStatus)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            // Get current leadsheet
            var getQuery = new GetLeadSheetQuery(id);
            var currentLeadSheet = await _mediator.Send(getQuery);

            if (currentLeadSheet == null)
            {
                return NotFound($"Leadsheet with ID {id} not found");
            }

            // Check ownership
            if (currentLeadSheet.CreatedBy != userId)
            {
                return Forbid("You don't have permission to modify this leadsheet");
            }

            // For now, return current status - full implementation would require domain commands
            _logger.LogInformation("Status transition requested for leadsheet {LeadSheetId} to {TargetStatus} by user {UserId}. Current status: {CurrentStatus}",
                id, targetStatus, userId, currentLeadSheet.Status);

            return Ok(currentLeadSheet);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error transitioning status for leadsheet {LeadSheetId}", id);
            return StatusCode(500, "An error occurred while updating the status");
        }
    }

    /// <summary>
    /// Get file information for a lead sheet (internal endpoint for FileDeliveryService).
    /// Returns the storage object key and metadata needed for digital delivery.
    /// </summary>
    /// <param name="id">Lead sheet ID</param>
    /// <returns>File information for delivery</returns>
    /// <remarks>
    /// This endpoint is intended for internal service-to-service communication.
    /// It returns the MinIO object key which should not be exposed to end users.
    /// </remarks>
    [HttpGet("{id:guid}/file-info")]
    [AllowAnonymous] // Internal service communication - secured by network isolation
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadSheetFileInfoResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeadSheetFileInfoResult>> GetFileInfo(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            var query = new GetLeadSheetFileInfoQuery(id);
            var result = await _mediator.Send(query);

            if (result == null)
            {
                _logger.LogWarning("File info requested for non-existent lead sheet {LeadSheetId}", id);
                return NotFound($"Leadsheet with ID {id} not found");
            }

            if (!result.HasMainFile)
            {
                _logger.LogWarning("File info requested for lead sheet {LeadSheetId} but no main file exists", id);
                return NotFound($"Leadsheet with ID {id} has no main file");
            }

            _logger.LogDebug("Retrieved file info for lead sheet {LeadSheetId}", id);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving file info for leadsheet {LeadSheetId}", id);
            return StatusCode(500, "An error occurred while retrieving file information");
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
        if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return userId;
        }
        return Guid.Empty;
    }
}