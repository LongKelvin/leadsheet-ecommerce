// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using OpenIddict.Abstractions;

using UserService.Application.Features.Auth.Commands;

using Result = UserService.Application.Common.Models.Result;

namespace UserService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterUserCommand request)
    {
        var result = await mediator.Send(request);
        return Ok(result);
    }

    [HttpPost("login")]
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
}