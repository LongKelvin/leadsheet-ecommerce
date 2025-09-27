// Ignore Spelling: Api

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UserService.Api.Models.UserProfiles;
using UserService.Application.Common.Models;
using UserService.Application.Features.Users.Commands;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.Queries;

namespace UserService.Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    [ApiExplorerSettings(GroupName = "user")]
    [Authorize] // Add authorization to require authentication for all endpoints
    public class UserController(IMediator mediator) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<UserDto>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<UserProfileDto>> GetUserProfile(string id)
        {
            // Convert from string to Guid
            if (!Guid.TryParse(id, out var userId))
            {
                return BadRequest("Invalid user ID format.");
            }

            var query = new GetCurrentUserProfileQuery(userId);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Result>> UpdateUserProfile([FromBody] UpdateUserProfileCommand request)
        {
            var result = await _mediator.Send(request);
            return result.Succeeded ? Ok(result) : BadRequest(result);
        }

        [HttpPut("{id}/profile-image")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<string>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Result<string>>> UpdateProfileImage(
            string id,
            [FromForm] UpdateProfileImageRequest request,
            [FromHeader(Name = "Authorization")] string authorization)
        {
            // Convert from string to Guid
            if (!Guid.TryParse(id, out var userId))
            {
                return BadRequest("Invalid user ID format.");
            }

            if (request.ImageFile == null)
            {
                return BadRequest("Image file is required.");
            }

            var command = new UpdateUserProfileImageCommand
            {
                UserId = userId,
                ImageFile = request.ImageFile!,
                AuthToken = string.IsNullOrEmpty(authorization) ? string.Empty : authorization.Replace("Bearer ", "")
            };

            var result = await _mediator.Send(command);
            return result.Succeeded ? Ok(result) : BadRequest(result);
        }
    }
}