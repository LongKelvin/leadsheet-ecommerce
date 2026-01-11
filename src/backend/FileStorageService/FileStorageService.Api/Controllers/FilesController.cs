using FileStorageService.Api.Models;
using FileStorageService.Application.DTOs;
using FileStorageService.Application.Features.Files.ConfirmUpload;
using FileStorageService.Application.Features.Files.ConfirmReplacement;
using FileStorageService.Application.Features.Files.Delete;
using FileStorageService.Application.Features.Files.Download;
using FileStorageService.Application.Features.Files.DownloadByObjectKey;
using FileStorageService.Application.Features.Files.GenerateUploadUrl;
using FileStorageService.Application.Features.Files.ReplaceFile;
using FileStorageService.Application.Features.Files.Share;
using FileStorageService.Application.Features.Files.Upload;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;

using MediatR;

using Microsoft.AspNetCore.Mvc;

namespace FileStorageService.Api.Controllers
{
    [ApiController]
    [Route("api/files")]
    public class FilesController(
        IMediator mediator,
        Services.IUserContextService userContextService,
        IMetadataRepository metadataRepository,
        IFileStorageService fileStorageService) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;
        private readonly Services.IUserContextService _userContextService = userContextService;
        private readonly IMetadataRepository _metadataRepository = metadataRepository;
        private readonly IFileStorageService _fileStorageService = fileStorageService;

        private Guid GetUserIdFromClaims()
        {
            return _userContextService.GetUserId();
        }

        private string GetAuthTokenFromHeader()
        {
            var authHeader = Request.Headers.Authorization.FirstOrDefault();
            return string.IsNullOrEmpty(authHeader) ? string.Empty : authHeader.Replace("Bearer ", "");
        }

        /// <summary>Download a file directly (streams file content) - requires authentication</summary>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> Download(Guid id, [FromHeader(Name = "Authorization")] string? authorization = null)
        {
            var query = new DownloadFileStreamQuery
            {
                FileId = id,
                UserId = GetUserIdFromClaims(),
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
            };
            var result = await _mediator.Send(query);
            if (result?.Stream == null)
                return NotFound();
            return File(result.Stream, result.ContentType, result.FileName);
        }

        /// <summary>Download a public file (like profile pictures) without authentication</summary>
        [HttpGet("public/{id}")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> DownloadPublic(Guid id)
        {
            // Check if file exists and retrieve metadata
            var metadataEntity = await _metadataRepository.GetByIdAsync(id);
            if (metadataEntity == null)
                return NotFound();

            // For now, only allow profile pictures (avatars) to be accessed publicly
            // This is determined by the file path pattern: users/{userId}/avatar/{fileId}
            var objectKey = new ObjectKey(metadataEntity.Path);
            if (!objectKey.Value.Contains("/avatar/"))
            {
                return BadRequest("File is not publicly accessible");
            }

            // Get file stream from storage without authentication
            var stream = await _fileStorageService.DownloadFileAsync(objectKey, CancellationToken.None);

            return File(stream, metadataEntity.ContentType, metadataEntity.Name);
        }

        /// <summary>Download a file by object key without authentication - used for preview images</summary>
        [HttpGet("by-key")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> DownloadByObjectKey([FromQuery] string key)
        {
            if (string.IsNullOrEmpty(key))
                return BadRequest("Object key is required");

            var query = new DownloadFileByObjectKeyQuery
            {
                ObjectKey = key
            };

            var result = await _mediator.Send(query);
            
            if (result?.Stream == null)
                return NotFound();

            return File(result.Stream, result.ContentType, result.FileName);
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
                Purpose = request.Purpose,
                EntityType = request.EntityType,
                EntityId = request.EntityId,
                UserId = request.UserId ?? GetUserIdFromClaims(),
                UserRoles = request.UserRoles,
                Tags = request.Tags,
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
            };
            var result = await _mediator.Send(command);
            
            // Return 201 Created for main files (frontend needs URL immediately)
            // Return 202 Accepted for thumbnails/previews (fire-and-forget, async processing)
            if (request.Purpose?.ToLowerInvariant() == "main")
            {
                return CreatedAtAction(
                    nameof(Download), 
                    new { id = result.FileId }, 
                    result);
            }
            
            return Accepted(result);
        }

        /// <summary>Generate pre-signed upload URL for direct client uploads - Critical for Draft workflow</summary>
        [HttpPost("upload-url")]
        [ProducesResponseType(typeof(GenerateUploadUrlResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GenerateUploadUrl([FromBody] GenerateUploadUrlRequest request, [FromHeader(Name = "Authorization")] string authorization)
        {
            if (string.IsNullOrEmpty(request.FileName))
                return BadRequest("FileName is required.");

            if (string.IsNullOrEmpty(request.ContentType))
                return BadRequest("ContentType is required.");

            if (string.IsNullOrEmpty(request.EntityType))
                return BadRequest("EntityType is required.");

            if (request.EntityId == Guid.Empty)
                return BadRequest("EntityId is required.");

            var command = new GenerateUploadUrlCommand
            {
                FileName = request.FileName,
                ContentType = request.ContentType,
                Purpose = request.Purpose,
                EntityType = request.EntityType,
                EntityId = request.EntityId,
                UserId = GetUserIdFromClaims(),
                FileSize = request.FileSize,
                Metadata = request.Metadata,
                ReplaceFileId = request.ReplaceFileId,
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
            };

            var result = await _mediator.Send(command);
            return Ok(GenerateUploadUrlResponse.FromDto(result));
        }

        /// <summary>Generate LeadSheet-specific presigned upload URL - Optimized for LeadSheet workflow</summary>
        [HttpPost("leadsheet/presign")]
        [ProducesResponseType(typeof(LeadSheetPresignResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GenerateLeadSheetUploadUrl([FromBody] LeadSheetPresignRequest request, [FromHeader(Name = "Authorization")] string authorization)
        {
            if (request.LeadSheetId == Guid.Empty)
                return BadRequest("LeadSheetId is required.");

            if (string.IsNullOrEmpty(request.FileType))
                return BadRequest("FileType is required.");

            // Validate file type
            if (!IsValidLeadSheetFileType(request.FileType))
                return BadRequest($"Invalid file type. Allowed types: main, audio, thumbnail");

            // Set defaults based on file type
            var (defaultFileName, defaultContentType, maxFileSize) = GetLeadSheetFileDefaults(request.FileType);

            var fileName = request.FileName ?? defaultFileName;
            var contentType = request.ContentType ?? defaultContentType;

            var command = new GenerateUploadUrlCommand
            {
                FileName = fileName,
                ContentType = contentType,
                Purpose = request.FileType,
                EntityType = "leadsheet",
                EntityId = request.LeadSheetId,
                UserId = GetUserIdFromClaims(),
                FileSize = request.FileSize ?? maxFileSize,
                Metadata = $"LeadSheet {request.FileType} file",
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
            };

            var result = await _mediator.Send(command);

            // Return LeadSheet-specific response with enhanced guidance
            var response = new LeadSheetPresignResponse
            {
                UploadUrl = result.UploadUrl,
                FileId = result.FileId,
                ObjectKey = result.ObjectKey,
                ExpiresAt = result.ExpiresAt,
                LeadSheetId = request.LeadSheetId,
                FileType = request.FileType,
                FileName = result.FileName,
                Instructions = "1. PUT file to uploadUrl, 2. Call /api/files/confirm-upload with fileId, 3. LeadSheet will auto-transition from Draft to Ready status",
                ConfirmUploadUrl = "/api/files/confirm-upload"
            };

            return Ok(response);
        }

        private static bool IsValidLeadSheetFileType(string fileType)
        {
            return fileType.ToLowerInvariant() switch
            {
                "main" or "audio" or "thumbnail" => true,
                _ => false
            };
        }

        private static (string fileName, string contentType, long maxFileSize) GetLeadSheetFileDefaults(string fileType)
        {
            return fileType.ToLowerInvariant() switch
            {
                "main" => ("leadsheet.pdf", "application/pdf", 10 * 1024 * 1024), // 10MB
                "audio" => ("preview.mp3", "audio/mpeg", 25 * 1024 * 1024),      // 25MB
                "thumbnail" => ("thumbnail.jpg", "image/jpeg", 5 * 1024 * 1024), // 5MB
                _ => ("file.bin", "application/octet-stream", 10 * 1024 * 1024)
            };
        }

        /// <summary>Confirm successful upload via pre-signed URL - Critical for Draft workflow completion</summary>
        [HttpPost("confirm-upload")]
        [ProducesResponseType(typeof(FileResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ConfirmUpload([FromBody] ConfirmUploadRequest request, [FromHeader(Name = "Authorization")] string authorization)
        {
            if (request.FileId == Guid.Empty)
                return BadRequest("FileId is required.");

            var command = new ConfirmUploadCommand
            {
                FileId = request.FileId,
                UserId = GetUserIdFromClaims(),
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", ""),
                ActualFileSize = request.FileSize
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

        /// <summary>Get secure download URL for a file</summary>
        [HttpGet("{id}/url")]
        [ProducesResponseType(typeof(SecureUrlResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSecureUrl(Guid id, [FromHeader(Name = "Authorization")] string? authorization = null)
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

        /// <summary>Replace an existing file with a new one - generates presigned URL for new file upload</summary>
        [HttpPost("replace")]
        [ProducesResponseType(typeof(ReplaceFileResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ReplaceFile([FromBody] ReplaceFileRequest request, [FromHeader(Name = "Authorization")] string authorization)
        {
            if (string.IsNullOrEmpty(request.ExistingFileId))
                return BadRequest("ExistingFileId is required.");

            if (string.IsNullOrEmpty(request.NewFileName))
                return BadRequest("NewFileName is required.");

            if (string.IsNullOrEmpty(request.ContentType))
                return BadRequest("ContentType is required.");

            if (request.FileSize <= 0)
                return BadRequest("FileSize must be greater than 0.");

            var command = new ReplaceFileCommand
            {
                ExistingFileId = request.ExistingFileId,
                NewFileName = request.NewFileName,
                ContentType = request.ContentType,
                FileSize = request.FileSize,
                UserId = GetUserIdFromClaims(),
                Metadata = request.Metadata,
                AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
            };

            try
            {
                var result = await _mediator.Send(command);
                return Ok(ReplaceFileResponse.FromDto(result));
            }
            catch (FileNotFoundException)
            {
                return NotFound("The specified file was not found.");
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
        }

        /// <summary>Confirm file replacement after upload completion</summary>
        [HttpPost("replace/confirm")]
        [ProducesResponseType(typeof(ConfirmReplacementResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> ConfirmFileReplacement([FromBody] ConfirmReplacementRequest request)
        {
            if (string.IsNullOrEmpty(request.NewFileId))
                return BadRequest("NewFileId is required.");

            if (!Guid.TryParse(request.NewFileId, out var newFileId))
                return BadRequest("Invalid NewFileId format.");

            var command = new ConfirmReplacementCommand
            {
                NewFileId = newFileId,
                UserId = GetUserIdFromClaims(),
                AuthToken = GetAuthTokenFromHeader(),
                LeadsheetId = request.LeadsheetId,
                ConfirmedAt = request.ConfirmedAt,
                Reason = request.Reason,
                Metadata = request.Metadata
            };

            try
            {
                var result = await _mediator.Send(command);
                return Ok(result);
            }
            catch (FileNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}