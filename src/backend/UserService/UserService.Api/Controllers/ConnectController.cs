using MediatR;

using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

using UserService.Application.Common.Models.Token;
using UserService.Application.Features.Auth.Commands;

namespace UserService.Api.Controllers;

[ApiController]
[Route("connect")]
public class ConnectController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    [HttpGet("authorize")]
    [HttpPost("authorize")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Authorize()
    {
        var request = HttpContext.GetOpenIddictServerRequest() ??
            throw new InvalidOperationException("OpenIddict request cannot be retrieved");

        var providerParam = request.GetParameter("provider")?.ToString();
        if (!string.IsNullOrEmpty(providerParam))
        {
            var authorizeCommand = new AuthorizeExternalProviderCommand
            {
                Provider = providerParam,
                RedirectUri = request.RedirectUri!,
                Scope = request.Scope!,
                State = request.State,
                ResponseType = request.ResponseType!,
                CodeChallenge = request.CodeChallenge,
                CodeChallengeMethod = request.CodeChallengeMethod,
                HttpContext = HttpContext
            };
            var result = await _mediator.Send(authorizeCommand);
            return result.IsSuccess ? Challenge(result.AuthenticationProperties!, result.AuthenticationScheme!)
                                    : BadRequest(result.Error);
        }

        return BadRequest(new TokenErrorResponse
        {
            Error = OpenIddictConstants.Errors.InteractionRequired,
            ErrorDescription = "Interactive authentication is required."
        });
    }

    [HttpGet("{provider}/callback")]
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> ExternalCallback(string provider, string state)
    {
        var callbackCommand = new HandleExternalCallbackCommand
        {
            Provider = provider,
            State = state,
            HttpContext = HttpContext
        };
        var result = await _mediator.Send(callbackCommand);
        return result.IsSuccess ? Redirect(result.RedirectUrl!) : BadRequest(result.Error);
    }

    [HttpPost("token")]
    public async Task<IActionResult> Exchange()
    {
        var request = HttpContext.GetOpenIddictServerRequest() ??
            throw new InvalidOperationException("OpenIddict request cannot be retrieved");

        if (request.IsAuthorizationCodeGrantType())
        {
            var authCodeCommand = new ExchangeAuthorizationCodeCommand
            {
                Code = request.Code!,
                Scopes = [.. request.GetScopes()],
                HttpContext = HttpContext
            };
            var result = await _mediator.Send(authCodeCommand);
            return result.IsSuccess ? SignIn(result.Principal!, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)
                                    : BadRequest(result.Error);
        }

        return BadRequest(new TokenErrorResponse
        {
            Error = OpenIddictConstants.Errors.UnsupportedGrantType,
            ErrorDescription = "The specified grant type is not supported."
        });
    }
}