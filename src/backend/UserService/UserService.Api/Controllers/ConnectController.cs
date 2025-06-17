using MediatR;

using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

using UserService.Application.Auth.Commands;
using UserService.Domain.Entities;

namespace UserService.Api.Controllers;

[ApiController]
[Route("connect")]
public class ConnectController(
    IMediator mediator,
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    private readonly IMediator _mediator = mediator;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly UserManager<ApplicationUser> _userManager = userManager;

    [HttpPost("token")]
    public async Task<IActionResult> Exchange()
    {
        var request = HttpContext.GetOpenIddictServerRequest() ??
            throw new InvalidOperationException("OpenIddict request cannot be retrieved");

        if (request.IsPasswordGrantType())
        {
            return await HandlePasswordFlow(request);
        }

        if (request.IsRefreshTokenGrantType())
        {
            return await HandleRefreshTokenFlow(request);
        }

        return BadRequest("Unsupported grant type");
    }

    private async Task<IActionResult> HandlePasswordFlow(OpenIddictRequest request)
    {
        var loginCommand = new LoginUserCommand(request.Username!, request.Password!);
        try
        {
            var loginResult = await _mediator.Send(loginCommand);
            if (!loginResult.Success)
            {
                return BadRequest(loginResult.Error);
            }

            var user = await _userManager.FindByEmailAsync(request.Username!);
            var principal = await _signInManager.CreateUserPrincipalAsync(user!);

            // Set the subject claim on the ClaimsIdentity
            principal.Identities.First().SetClaim(OpenIddictConstants.Claims.Subject, user!.Id.ToString());
            principal.SetScopes(request.GetScopes());

            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }
        catch (Exception ex)
        {
            return BadRequest($"Login failed: {ex.Message}");
        }
    }

    private async Task<IActionResult> HandleRefreshTokenFlow(OpenIddictRequest request)
    {
        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded)
        {
            return Forbid(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        var userId = result.Principal.GetClaim(OpenIddictConstants.Claims.Subject);
        var user = await _userManager.FindByIdAsync(userId!)
            ?? throw new InvalidOperationException("User not found.");

        var principal = await _signInManager.CreateUserPrincipalAsync(user);

        // Set the subject claim on the ClaimsIdentity
        principal.Identities.First().SetClaim(OpenIddictConstants.Claims.Subject, user!.Id.ToString());
        principal.SetScopes(request.GetScopes());

        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}