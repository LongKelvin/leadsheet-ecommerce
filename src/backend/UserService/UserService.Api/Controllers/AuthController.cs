// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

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
public class AuthController(
    IMediator mediator,
    ILogger<AuthController> logger,
    IDistributedCache _cache) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Result<UserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Register([FromBody] RegisterUserCommand request)
        => Ok(await mediator.Send(request));

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    public async Task<IActionResult> Login([FromBody] LoginUserCommand request)
        => Ok(await mediator.Send(request));

    [HttpPost("confirm-email")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailCommand request)
    {
        var result = await mediator.Send(request);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordCommand cmd)
    {
        var userId = User.FindFirst(OpenIddictConstants.Claims.Subject)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized(Result.Failure("Unauthorized", "User not authenticated"));

        var result = await mediator.Send(cmd);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("request-password-reset")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    public async Task<IActionResult> RequestReset([FromBody] RequestPasswordResetCommand cmd)
    {
        var result = await mediator.Send(cmd);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCommand cmd)
    {
        var result = await mediator.Send(cmd);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        try
        {
            await HttpContext.SignOutAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            return Ok(Result.Success("Logout successful."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Logout failed.");
            return BadRequest(Result.Failure("Logout failed.", ex.Message));
        }
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(Result<UserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentUser()
    {
        try
        {
            if (User.FindFirst(OpenIddictConstants.Claims.Subject)?.Value is not string userIdStr ||
                !Guid.TryParse(userIdStr, out var userId))
            {
                return BadRequest(Result.Failure("Invalid token", "User ID not found or invalid in token"));
            }

            var user = await mediator.Send(new GetUserByIdQuery(userId));
            if (user is null)
                return NotFound(Result.Failure("User not found", "User does not exist"));

            return Ok(Result<UserDto>.Success(user.Data!, "User data retrieved successfully"));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving user data");
            return StatusCode(500, Result.Failure("Error", "An error occurred while retrieving user data"));
        }
    }

    [HttpGet("client-id/{provider}")]
    [ProducesResponseType(typeof(Result<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuthClientId(string provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
            return BadRequest(Result<string>.Failure("Provider required", "Provider cannot be empty"));

        var result = await mediator.Send(new GetProviderClientIdQuery(provider));
        return result.Succeeded ? Ok(result) : NotFound(Result<string>.Failure($"Client Id for {provider} not found"));
    }

    [HttpGet("validate-state")]
    public async Task<IActionResult> ValidateState(string state)
    {
        var cachedState = await _cache.GetStringAsync($"oidc-state:{state}");
        return Ok(new { isValid = cachedState == state });
    }
}