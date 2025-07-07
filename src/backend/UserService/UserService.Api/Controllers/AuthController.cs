// Ignore Spelling: Auth

using System.Security.Claims;

using MediatR;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

using UserService.Application.Common.Models;
using UserService.Application.Features.Auth.Commands;
using UserService.Application.Features.Auth.Queries;
using UserService.Application.Features.Users.DTOs;
using UserService.Application.Features.Users.Queries;

namespace UserService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[ApiExplorerSettings(GroupName = "auth")]
public class AuthController(IMediator mediator, ILogger<AuthController> logger) : ControllerBase
{
    private readonly ILogger<AuthController> _logger = logger;

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<UserDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterUserCommand request)
    {
        var result = await mediator.Send(request);
        return Ok(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginUserCommand request)
    {
        var result = await mediator.Send(request);
        return Ok(result);
    }

    [HttpPost("confirm-email")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result>> ConfirmEmail([FromBody] ConfirmEmailCommand request)
    {
        var result = await mediator.Send(request);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordCommand cmd)
    {
        var userId = User.FindFirst(OpenIddictConstants.Claims.Subject)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(Result.Failure("Unauthorized", "User not authenticated"));

        var result = await mediator.Send(cmd);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("request-password-reset")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestReset([FromBody] RequestPasswordResetCommand cmd)
    {
        var result = await mediator.Send(cmd);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCommand cmd)
    {
        var result = await mediator.Send(cmd);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        try
        {
            await HttpContext.SignOutAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            return Ok(Result.Success("Logout successful."));
        }
        catch (Exception ex)
        {
            return BadRequest(Result.Failure("Logout failed.", ex.Message));
        }
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<UserDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCurrentUser()
    {
        try
        {
            if (User.FindFirst(ClaimTypes.NameIdentifier)?.Value is not string userId ||
                !Guid.TryParse(userId, out var userIdGuid))
            {
                return BadRequest(new
                {
                    succeeded = false,
                    message = "User ID not found or invalid in token",
                    data = (object)null,
                    errors = new[] { "Invalid token claims" }
                });
            }

            var user = await mediator.Send(new GetUserByIdQuery(userIdGuid));

            if (user is null)
            {
                return NotFound(new
                {
                    succeeded = false,
                    message = "User not found",
                    data = (object)null,
                    errors = new[] { "User does not exist" }
                });
            }

            return Ok(new
            {
                succeeded = true,
                message = "User data retrieved successfully",
                data = user,
                errors = Array.Empty<string>()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving current user data");

            return StatusCode(500, new
            {
                succeeded = false,
                message = "An error occurred while retrieving user data",
                data = (object)null,
                errors = new[] { "Internal server error" }
            });
        }
    }

    [HttpGet("client-id/{provider}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<string>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAuthClientId(string provider)
    {
        if (string.IsNullOrEmpty(provider))
            throw new ArgumentNullException(provider);

        var getClientIdByPeroviderQuery = new GetProviderClientIdQuery(provider);
        var result = await mediator.Send(getClientIdByPeroviderQuery);

        if (!result.Succeeded)
            return NotFound(new
            {
                succeeded = false,
                message = "Client Id not found",
                data = (object)null,
                errors = new[] { $"Client Id for {provider} does not exist" }
            });

        return Ok(result);
    }
}