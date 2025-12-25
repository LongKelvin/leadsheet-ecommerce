// Ignore Spelling: Api

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using UserService.Api.Models.UserProfiles;
using UserService.Application.Common.Models;
using UserService.Application.Features.Users.Commands;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.Exceptions;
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

        /// <summary>
        /// Creates a guest user for anonymous purchases.
        /// Guest users can complete purchases but cannot login until converted to full account.
        /// </summary>
        [HttpPost("guest")]
        [AllowAnonymous] // Allow anonymous calls from OrderService
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(CreateGuestUserResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CreateGuestUserResponse>> CreateGuestUser([FromBody] CreateGuestUserCommand command)
        {
            try
            {
                var result = await _mediator.Send(command);
                return CreatedAtAction(nameof(GetUserProfile), new { id = result.GuestUserId }, result);
            }
            catch (UserAlreadyExistsException ex)
            {
                // Return 409 Conflict with clear message for frontend to redirect to login
                return Conflict(new 
                { 
                    error = ex.Message,
                    email = ex.Email,
                    requiresLogin = true,
                    message = "This email is already registered. Please sign in to continue."
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Converts a guest user account to a full account with password.
        /// Allows guest users to access their purchases by creating a permanent account.
        /// </summary>
        [HttpPost("{id}/convert")]
        [AllowAnonymous] // Allow conversion without authentication
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ConvertGuestToFullAccountResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ConvertGuestToFullAccountResponse>> ConvertGuestUser(
            string id,
            [FromBody] ConvertGuestUserRequest request)
        {
            if (!Guid.TryParse(id, out var userId))
            {
                return BadRequest(new { error = "Invalid user ID format" });
            }

            try
            {
                var command = new ConvertGuestToFullAccountCommand
                {
                    UserId = userId,
                    Password = request.Password
                };

                var result = await _mediator.Send(command);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }

    /// <summary>
    /// Request model for guest user conversion.
    /// </summary>
    public sealed class ConvertGuestUserRequest
    {
        public string Password { get; set; } = string.Empty;
    }
}