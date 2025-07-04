using MediatR;

using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

using UserService.Api.Extensions.StringExtensions;
using UserService.Application.Common.Models.Token;
using UserService.Application.Features.Auth.Commands;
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

        return BadRequest(new TokenErrorResponse
        {
            Error = "unsupported_grant_type",
            ErrorDescription = "The specified grant type is not supported."
        });
    }

    private async Task<IActionResult> HandlePasswordFlow(OpenIddictRequest request)
    {
        var loginCommand = new LoginUserCommand(request.Username!, request.Password!);

        try
        {
            var loginResult = await _mediator.Send(loginCommand);
            if (!loginResult.Succeeded)
            {
                var properties = new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.InvalidGrant,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = loginResult!.Errors!.ToSingleString()
                });

                return Forbid(properties, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            }

            var user = await _userManager.FindByEmailAsync(request.Username!);
            if (user is null)
            {
                return BadRequest(new TokenErrorResponse
                {
                    Error = "invalid_grant",
                    ErrorDescription = "User not found."
                });
            }

            var principal = await _signInManager.CreateUserPrincipalAsync(user);
            principal.Identities.First().SetClaim(OpenIddictConstants.Claims.Subject, user.Id.ToString());
            principal.SetScopes(request.GetScopes());

            // Add additional claims
            principal.SetClaim(OpenIddictConstants.Claims.Email, user.Email);
            principal.SetClaim(OpenIddictConstants.Claims.Name, user.UserName ?? user.UserName);

            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }
        catch (Exception ex)
        {
            return BadRequest(new TokenErrorResponse
            {
                Error = "server_error",
                ErrorDescription = $"An error occurred during authentication: {ex.Message}"
            });
        }
    }

    private async Task<IActionResult> HandleRefreshTokenFlow(OpenIddictRequest request)
    {
        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded)
        {
            return Forbid(new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.InvalidGrant,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Invalid or expired refresh token."
            }), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        var userId = result.Principal.GetClaim(OpenIddictConstants.Claims.Subject);
        var user = await _userManager.FindByIdAsync(userId!);
        if (user is null || !await _signInManager.CanSignInAsync(user))
        {
            return Forbid(new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.InvalidGrant,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "The user cannot sign in."
            }), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        var principal = await _signInManager.CreateUserPrincipalAsync(user);
        principal.Identities.First().SetClaim(OpenIddictConstants.Claims.Subject, user.Id.ToString());
        principal.SetScopes(request.GetScopes());

        // Add additional claims
        principal.SetClaim(OpenIddictConstants.Claims.Email, user.Email);
        principal.SetClaim(OpenIddictConstants.Claims.Name, user.UserName ?? user.UserName);

        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    [HttpGet("google")]
    [AllowAnonymous]
    public IActionResult GoogleLogin(string? returnUrl = null)
    {

        returnUrl = "http://localhost:4200/home/";

        var properties = new AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(GoogleCallback), new { returnUrl })
        };
        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    [HttpGet("google/callback")]
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> GoogleCallback(string? returnUrl = null)
    {
        var authResult = await HttpContext.AuthenticateAsync(GoogleDefaults.AuthenticationScheme);
        var command = new GoogleLoginCommand
        {
            AuthenticationResult = authResult,
            ReturnUrl = returnUrl
        };

        var result = await _mediator.Send(command);
        if (!result.Succeeded || result.Principal == null)
        {
            return BadRequest(result.Error ?? new TokenErrorResponse
            {
                Error = OpenIddictConstants.Errors.InvalidGrant,
                ErrorDescription = "External authentication failed."
            });
        }

        return SignIn(result.Principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    [HttpPost("revoke")]
    [Authorize(AuthenticationSchemes = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)]
    public async Task<IActionResult> Revoke()
    {
        var request = HttpContext.GetOpenIddictServerRequest() ??
            throw new InvalidOperationException("OpenIddict request cannot be retrieved");

        // Try to revoke the token
        return SignOut(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
}