using System.Security.Claims;

using FileStorageService.Api.Models;
using FileStorageService.Application.DTOs;
using FileStorageService.Application.Features.Files.Delete;
using FileStorageService.Application.Features.Files.Download;
using FileStorageService.Application.Features.Files.Share;
using FileStorageService.Application.Features.Files.Upload;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FileStorageService.Api.Controllers
{
    [ApiController]
    [Route("api/files")]
    [Authorize(Policy = "RequireFileAccess")] // Use proper authorization policy with OpenIddict

    public class FilesController(IMediator mediator) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;

        private Guid GetUserIdFromClaims()
        {
            // Extract user ID from OpenIddict token claims
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value
                ?? User.FindFirst("user_id")?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
            {
                throw new UnauthorizedAccessException("User ID not found in token claims");
            }

            return Guid.TryParse(userIdClaim, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user ID format");
        }

        private string GetAuthTokenFromHeader()
        {
            var authHeader = Request.Headers.Authorization.FirstOrDefault();
            return string.IsNullOrEmpty(authHeader) ? string.Empty : authHeader.Replace("Bearer ", "");
        }

        /// <summary>Download a file</summary>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(FileResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Download(Guid id, [FromHeader(Name = "Authorization")] string authorization)
        {
            var query = new DownloadFileQuery
            {
                FileId = id,
                UserId = GetUserIdFromClaims(),
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
            };
            var result = await _mediator.Send(query);
            if (string.IsNullOrEmpty(result.Url))
                return NotFound();
            return Ok(result);
        }

        /// <summary>Upload a file with metadata</summary>
        [HttpPost("upload")]
        [ProducesResponseType(typeof(UploadFileResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Upload([FromForm] UploadFileRequest request, [FromHeader(Name = "Authorization")] string authorization)
        {
            if (request.File == null)
                return BadRequest("File is required.");
            var command = new UploadFileCommand
            {
                File = new FileUploadDto
                {
                    Name = request.File.FileName,
                    Content = request.File.OpenReadStream(),
                    ContentType = request.File.ContentType,
                    Size = request.File.Length
                },
                UserId = GetUserIdFromClaims(),
                LeadSheetId = request.LeadSheetId,
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
            };
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        /// <summary>Delete a file</summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Delete(Guid id, [FromHeader(Name = "Authorization")] string authorization)
        {
            var command = new DeleteFileCommand
            {
                FileId = id,
                UserId = GetUserIdFromClaims(),
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
            };
            await _mediator.Send(command);
            return NoContent();
        }

        /// <summary>Share file with users</summary>
        [HttpPost("share")]
        [ProducesResponseType(typeof(ShareFileResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Share([FromBody] ShareFileRequest request, [FromHeader(Name = "Authorization")] string authorization)
        {
            var results = new List<bool>();
            foreach (var recipientId in request.UserIds)
            {
                var command = new ShareFileCommand
                {
                    FileId = request.FileId,
                    SharerUserId = GetUserIdFromClaims(),
                    RecipientUserId = recipientId,
                    AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", ""),
                    Expiration = null // or from request
                };
                var result = await _mediator.Send(command);
                results.Add(result);
            }
            return Ok(new ShareFileResponse
            {
                Success = results.All(x => x),
                Message = results.All(x => x) ? "File shared successfully." : "Some shares failed."
            });
        }

        /// <summary>List files by filters</summary>
        [HttpGet]
        [ProducesResponseType(typeof(ListFilesResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> List([FromQuery] ListFilesQuery query, [FromHeader(Name = "Authorization")] string authorization)
        {
            query.OwnerId = GetUserIdFromClaims();
            // AuthToken can be used in query if needed
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        /// <summary>Get a secure download URL for a file</summary>
        [HttpGet("{id}/url")]
        [ProducesResponseType(typeof(SecureUrlResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSecureUrl(Guid id, [FromHeader(Name = "Authorization")] string authorization)
        {
            var query = new DownloadFileQuery
            {
                FileId = id,
                UserId = GetUserIdFromClaims(),
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
            };
            var result = await _mediator.Send(query);
            if (string.IsNullOrEmpty(result.Url))
                return NotFound();
            return Ok(new SecureUrlResponse
            {
                Url = result.Url,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10)
            });
        }
    }
}
