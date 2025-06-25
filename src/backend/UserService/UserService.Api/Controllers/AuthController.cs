// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

using UserService.Application.Common.Models;
using UserService.Application.Features.Auth.Commands;

namespace UserService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterUserCommand request)
    {
        var result = await mediator.Send(request);
        return Ok(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginUserCommand request)
    {
        var result = await mediator.Send(request);
        return Ok(result);
    }

    [HttpPost("confirm-email")]
    [AllowAnonymous]
    public async Task<ActionResult<Application.Common.Models.Result>> ConfirmEmail([FromBody] ConfirmEmailCommand request)
    {
        var result = await mediator.Send(request);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordCommand cmd)
    {
        var userId = User.FindFirst(OpenIddictConstants.Claims.Subject)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(Result.Failure("Unauthorized", "User not authenticated"));

        var result = await mediator.Send(cmd);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("request-password-reset")]
    public async Task<IActionResult> RequestReset([FromBody] RequestPasswordResetCommand cmd)
    {
        var result = await mediator.Send(cmd);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCommand cmd)
    {
        var result = await mediator.Send(cmd);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("logout")]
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
}