using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace LeadService.Api.Controllers;

[Route("api/leadsheets/{leadsheetId:guid}/files")]
[ApiController]
[ApiExplorerSettings(GroupName = "files")]
[Authorize] // Require authentication for file operations
public class FilesController(ILogger<FilesController> logger) : ControllerBase
{
    private readonly ILogger<FilesController> _logger = logger;

    /// <summary>
    /// Upload main leadsheet file (PDF)
    /// </summary>
    /// <param name="leadsheetId">Leadsheet ID</param>
    /// <param name="file">PDF file</param>
    /// <returns>File upload result</returns>
    [HttpPost("main")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB limit
    public async Task<ActionResult> UploadMainFile(Guid leadsheetId, IFormFile file)
    {
        try
        {
            if (leadsheetId == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest("No file provided");
            }

            // Validate file type
            if (!file.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Only PDF files are allowed for main leadsheet files");
            }

            // Validate file size (10MB max)
            if (file.Length > 10 * 1024 * 1024)
            {
                return BadRequest("File size cannot exceed 10MB");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            // TODO: Integrate with FileStorageService
            // This is a placeholder for FileStorageService integration
            _logger.LogInformation("Uploading main file {FileName} for leadsheet {LeadSheetId} by user {UserId}", 
                file.FileName, leadsheetId, userId);

            return Ok(new 
            { 
                message = "File upload endpoint ready - FileStorageService integration pending",
                leadsheetId,
                fileName = file.FileName,
                fileSize = file.Length,
                contentType = file.ContentType
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading main file for leadsheet {LeadSheetId}", leadsheetId);
            return StatusCode(500, "An error occurred while uploading the file");
        }
    }

    /// <summary>
    /// Upload audio preview file
    /// </summary>
    /// <param name="leadsheetId">Leadsheet ID</param>
    /// <param name="file">Audio file</param>
    /// <returns>File upload result</returns>
    [HttpPost("audio")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [RequestSizeLimit(50 * 1024 * 1024)] // 50MB limit for audio
    public async Task<ActionResult> UploadAudioPreview(Guid leadsheetId, IFormFile file)
    {
        try
        {
            if (leadsheetId == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest("No file provided");
            }

            // Validate audio file type
            var allowedAudioTypes = new[] { "audio/mpeg", "audio/mp3", "audio/wav", "audio/ogg" };
            if (!allowedAudioTypes.Contains(file.ContentType.ToLowerInvariant()))
            {
                return BadRequest("Only MP3, WAV, and OGG audio files are allowed");
            }

            // Validate file size (50MB max)
            if (file.Length > 50 * 1024 * 1024)
            {
                return BadRequest("Audio file size cannot exceed 50MB");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            // TODO: Integrate with FileStorageService
            _logger.LogInformation("Uploading audio preview {FileName} for leadsheet {LeadSheetId} by user {UserId}", 
                file.FileName, leadsheetId, userId);

            return Ok(new 
            { 
                message = "Audio upload endpoint ready - FileStorageService integration pending",
                leadsheetId,
                fileName = file.FileName,
                fileSize = file.Length,
                contentType = file.ContentType
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading audio preview for leadsheet {LeadSheetId}", leadsheetId);
            return StatusCode(500, "An error occurred while uploading the audio file");
        }
    }

    /// <summary>
    /// Upload thumbnail image
    /// </summary>
    /// <param name="leadsheetId">Leadsheet ID</param>
    /// <param name="file">Image file</param>
    /// <returns>File upload result</returns>
    [HttpPost("thumbnail")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [RequestSizeLimit(5 * 1024 * 1024)] // 5MB limit for images
    public async Task<ActionResult> UploadThumbnail(Guid leadsheetId, IFormFile file)
    {
        try
        {
            if (leadsheetId == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest("No file provided");
            }

            // Validate image file type
            var allowedImageTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp" };
            if (!allowedImageTypes.Contains(file.ContentType.ToLowerInvariant()))
            {
                return BadRequest("Only JPEG, PNG, and WebP image files are allowed");
            }

            // Validate file size (5MB max)
            if (file.Length > 5 * 1024 * 1024)
            {
                return BadRequest("Image file size cannot exceed 5MB");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            // TODO: Integrate with FileStorageService
            _logger.LogInformation("Uploading thumbnail {FileName} for leadsheet {LeadSheetId} by user {UserId}", 
                file.FileName, leadsheetId, userId);

            return Ok(new 
            { 
                message = "Thumbnail upload endpoint ready - FileStorageService integration pending",
                leadsheetId,
                fileName = file.FileName,
                fileSize = file.Length,
                contentType = file.ContentType
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading thumbnail for leadsheet {LeadSheetId}", leadsheetId);
            return StatusCode(500, "An error occurred while uploading the thumbnail");
        }
    }

    /// <summary>
    /// Delete a file associated with a leadsheet
    /// </summary>
    /// <param name="leadsheetId">Leadsheet ID</param>
    /// <param name="fileType">Type of file to delete (main, audio, thumbnail)</param>
    /// <returns>Delete confirmation</returns>
    [HttpDelete("{fileType}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteFile(Guid leadsheetId, string fileType)
    {
        try
        {
            if (leadsheetId == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            var allowedFileTypes = new[] { "main", "audio", "thumbnail" };
            if (!allowedFileTypes.Contains(fileType.ToLowerInvariant()))
            {
                return BadRequest("Invalid file type. Allowed types: main, audio, thumbnail");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            // TODO: Integrate with FileStorageService for file deletion
            _logger.LogInformation("Deleting {FileType} file for leadsheet {LeadSheetId} by user {UserId}", 
                fileType, leadsheetId, userId);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting {FileType} file for leadsheet {LeadSheetId}", fileType, leadsheetId);
            return StatusCode(500, "An error occurred while deleting the file");
        }
    }

    /// <summary>
    /// Download a file (with proper authorization)
    /// </summary>
    /// <param name="leadsheetId">Leadsheet ID</param>
    /// <param name="fileType">Type of file to download</param>
    /// <returns>File content</returns>
    [HttpGet("{fileType}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DownloadFile(Guid leadsheetId, string fileType)
    {
        try
        {
            if (leadsheetId == Guid.Empty)
            {
                return BadRequest("Invalid leadsheet ID");
            }

            var allowedFileTypes = new[] { "main", "audio", "thumbnail" };
            if (!allowedFileTypes.Contains(fileType.ToLowerInvariant()))
            {
                return BadRequest("Invalid file type. Allowed types: main, audio, thumbnail");
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("User not authenticated");
            }

            // TODO: Implement authorization logic
            // - Check if user owns the leadsheet OR
            // - Check if user has purchased the leadsheet OR  
            // - Check if leadsheet is free/public

            // TODO: Integrate with FileStorageService for file download
            _logger.LogInformation("Download request for {FileType} file of leadsheet {LeadSheetId} by user {UserId}", 
                fileType, leadsheetId, userId);

            return Ok(new 
            { 
                message = "File download endpoint ready - FileStorageService integration and authorization pending",
                leadsheetId,
                fileType,
                userId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading {FileType} file for leadsheet {LeadSheetId}", fileType, leadsheetId);
            return StatusCode(500, "An error occurred while downloading the file");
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