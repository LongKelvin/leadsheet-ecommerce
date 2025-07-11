using System.Security.Claims;

using MediatR;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OpenIddict.Abstractions;

using UserService.Application.Common.Models.Auth;
using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Features.Auth.Handlers;

public class HandleExternalLoginCallbackCommandHandler(
    SignInManager<ApplicationUser> signInManager,
    IUserRepository userRepository,
    IHttpContextAccessor httpContextAccessor,
    ILogger<HandleExternalLoginCallbackCommandHandler> logger,
     IOptions<Common.Models.ExternalAuth.AuthenticationOptions> authOptions)
    : IRequestHandler<HandleExternalLoginCallbackCommand, AuthenticationResult>
{
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
    private readonly ILogger<HandleExternalLoginCallbackCommandHandler> _logger = logger;

    private readonly List<string> _externalSchemes = authOptions.Value.ExternalSchemes;

    public async Task<AuthenticationResult> Handle(HandleExternalLoginCallbackCommand request, CancellationToken cancellationToken)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
            return AuthenticationResult.Failure("HTTP context is not available.");

        var info = await _signInManager.GetExternalLoginInfoAsync()
                   ?? await TryGetExternalLoginInfoFromSchemes(httpContext);

        if (info is null)
            return AuthenticationResult.Failure("External login information could not be retrieved.");

        var user = await _userRepository.GetOrCreateUserFromExternalLoginAsync(info);
        if (user is null)
            return AuthenticationResult.Failure("Failed to find or create a local user for the external login.");

        var principal = await _signInManager.CreateUserPrincipalAsync(user);
        principal.SetScopes(request.Scopes);

        await httpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        return AuthenticationResult.Success(principal);
    }

    private async Task<ExternalLoginInfo?> TryGetExternalLoginInfoFromSchemes(HttpContext httpContext)
    {
        var result = await httpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);
        if (!result.Succeeded || result.Principal is null)
        {
            foreach (var scheme in _externalSchemes)
            {
                try
                {
                    result = await httpContext.AuthenticateAsync(scheme);
                    if (result.Succeeded && result.Principal is not null)
                        break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while authenticating with scheme {Scheme}", scheme);
                }
            }
        }

        return result.Succeeded && result.Principal is not null
            ? CreateExternalLoginInfo(result)
            : null;
    }

    private static ExternalLoginInfo? CreateExternalLoginInfo(AuthenticateResult result)
    {
        var principal = result.Principal;
        if (principal is null || !result.Succeeded)
            return null;

        var loginProvider = result.Ticket?.AuthenticationScheme ?? "Unknown";
        var providerKey = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? principal.FindFirstValue("sub")
                        ?? principal.FindFirstValue("id");

        if (string.IsNullOrEmpty(providerKey))
            return null;

        var displayName = principal.FindFirstValue(ClaimTypes.Name)
                         ?? principal.FindFirstValue("name")
                         ?? principal.FindFirstValue(ClaimTypes.Email);

        return new ExternalLoginInfo(principal, loginProvider, providerKey, displayName!)
        {
            AuthenticationTokens = result.Properties?.GetTokens()
        };
    }
}