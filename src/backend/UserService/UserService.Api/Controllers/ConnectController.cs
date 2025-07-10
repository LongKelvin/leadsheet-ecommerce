using MediatR;

using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

using UserService.Api.Extensions;
using UserService.Api.Extensions.CacheExtensions;
using UserService.Api.Extensions.StringExtensions;
using UserService.Application.Common.Models.Auth;
using UserService.Application.Common.Models.ExternalAuth;
using UserService.Application.Common.Models.Token;
using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Entities;

namespace UserService.Api.Controllers
{
    [ApiController]
    [Route("connect")]
    public class ConnectController(
        IMediator mediator,
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IDistributedCache cache) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;
        private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IDistributedCache _cache = cache;

        private ForbidResult ForbidWithError(string error, string description) =>
            Forbid(new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
            }), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

        [HttpPost("token")]
        [Produces("application/json")]
        public async Task<IActionResult> Exchange()
        {
            var request = HttpContext.GetOpenIddictServerRequest() ??
                throw new InvalidOperationException("The OpenID Connect request cannot be found.");

            return request.GrantType switch
            {
                OpenIddictConstants.GrantTypes.Password => await HandlePasswordFlow(request),
                OpenIddictConstants.GrantTypes.RefreshToken => await HandleRefreshTokenFlow(request),
                OpenIddictConstants.GrantTypes.AuthorizationCode => await HandleExchangeAuthCodeFlow(),
                _ => throw new InvalidOperationException("Unsupported grant type.")
            };
        }

        [HttpGet("authorize")]
        [HttpPost("authorize")]
        public async Task<IActionResult> Authorize(string? correlationId = null)
        {
            var request = HttpContext.GetOpenIddictServerRequest() ??
                throw new InvalidOperationException("The OpenID Connect request cannot be found.");

            if (!string.IsNullOrEmpty(correlationId))
                return await CompleteExternalLogin(correlationId);

            if (request.HasParameter("provider"))
            {
                correlationId = Guid.NewGuid().ToString();

                // Store state in Redis for frontend validation
                await _cache.SetStringAsync(
                    $"oidc-state:{request.State}",
                    request!.State!,
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) }
                );

                var originalRequestData = new OriginalRequestData
                {
                    ClientId = request.ClientId,
                    RedirectUri = request.RedirectUri,
                    ResponseType = request.ResponseType,
                    Scope = request.Scope,
                    State = request.State,
                    CodeChallenge = request.CodeChallenge,
                    CodeChallengeMethod = request.CodeChallengeMethod,
                    Nonce = request.Nonce,
                    ResponseMode = request.ResponseMode,
                    Scopes = [.. request.GetScopes()],
                    Parameters = request!.GetParameters()!
                        .Where(p => p.Key != "provider")
                        .ToDictionary(p => p.Key, p => p.Value.ToString())!
                };

                await _cache.SetJsonAsync(RedisOidcCacheKeys.OidcRequest(correlationId), originalRequestData, TimeSpan.FromMinutes(10));

                var command = new ChallengeExternalProviderCommand
                {
                    Provider = request.GetParameter("provider")!.Value.ToString()!.CapitalizeFirstLetter()!,
                    ReturnUrl = Url.Action(nameof(ExternalLoginCallback), "Connect", new { correlationId })!
                };

                var result = await _mediator.Send(command);
                if (result.IsSuccess)
                {
                    result.AuthenticationProperties!.Items["correlation_id"] = correlationId;
                    return Challenge(result.AuthenticationProperties, result.Provider!);
                }

                return BadRequest(result.Error);
            }

            return BadRequest(new { error = "A login provider must be specified." });
        }

        [HttpGet("externallogincallback")]
        [HttpPost("externallogincallback")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ExternalLoginCallback(string? correlationId = null)
        {
            var externalResult = await HttpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);
            correlationId ??= externalResult.Properties?.Items.TryGetValue("correlation_id", out var cid) == true ? cid : null;

            if (string.IsNullOrEmpty(correlationId))
                return BadRequest(new { error = "Missing correlation ID." });

            var originalRequestData = await _cache.GetJsonAsync<OriginalRequestData>(RedisOidcCacheKeys.OidcRequest(correlationId));
            if (originalRequestData is null)
                return BadRequest(new { error = "Original request context not found or expired." });

            var result = await _mediator.Send(new HandleExternalLoginCallbackCommand { Scopes = originalRequestData.Scopes });

            if (!result.IsSuccess)
            {
                await _cache.RemoveAsync(RedisOidcCacheKeys.OidcRequest(correlationId));

                var errorUrl = originalRequestData.ToOidcServerErrorRedirect(result.Error);
                return Redirect(errorUrl);
            }

            var completionData = new CompletionData
            {
                UserId = result.Principal!.FindFirst(OpenIddictConstants.Claims.Subject)?.Value,
                Claims = result.Principal.ToClaimData()
            };

            await _cache.SetJsonAsync(RedisOidcCacheKeys.OidcCompletion(correlationId), completionData);

            var url = originalRequestData.BuildAuthorizeUrl(correlationId);
            return Redirect(url);
        }

        [HttpGet("logout"), HttpPost("logout")]
        public IActionResult Logout()
        {
            return SignOut(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        private async Task<IActionResult> CompleteExternalLogin(string correlationId)
        {
            var completion = await _cache.GetJsonAsync<CompletionData>(RedisOidcCacheKeys.OidcCompletion(correlationId));
            var originalRequestData = await _cache.GetJsonAsync<OriginalRequestData>(RedisOidcCacheKeys.OidcRequest(correlationId));

            if (completion is null || originalRequestData is null)
                return BadRequest(new { error = "Required data not found or expired." });

            await _cache.RemoveAsync(RedisOidcCacheKeys.OidcCompletion(correlationId));
            await _cache.RemoveAsync(RedisOidcCacheKeys.OidcRequest(correlationId));

            var user = await _userManager.FindByIdAsync(completion.UserId!);
            if (user is null)
                return BadRequest(new { error = "User not found." });

            var principal = await _signInManager.CreateUserPrincipalAsync(user);
            principal.Identities.First().SetClaim(OpenIddictConstants.Claims.Subject, user.Id.ToString());
            principal.SetScopes(originalRequestData.Scopes);

            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        private async Task<IActionResult> HandlePasswordFlow(OpenIddictRequest request)
        {
            var loginResult = await _mediator.Send(new LoginUserCommand(request.Username!, request.Password!));

            if (!loginResult.Succeeded)
                return ForbidWithError(OpenIddictConstants.Errors.InvalidGrant, loginResult.Errors!.ToSingleString());

            var user = await _userManager.FindByEmailAsync(request.Username!);
            if (user is null)
                return BadRequest(new TokenErrorResponse { Error = "invalid_grant", ErrorDescription = "User not found." });

            var principal = await _signInManager.CreateUserPrincipalAsync(user);
            principal.Identities.First().SetClaim(OpenIddictConstants.Claims.Subject, user.Id.ToString());
            principal.SetScopes(request.GetScopes());

            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        private async Task<IActionResult> HandleRefreshTokenFlow(OpenIddictRequest request)
        {
            var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

            if (!result.Succeeded)
                return ForbidWithError(OpenIddictConstants.Errors.InvalidGrant, "Invalid or expired refresh token.");

            var userId = result.Principal.GetClaim(OpenIddictConstants.Claims.Subject);
            var user = await _userManager.FindByIdAsync(userId!);

            if (user is null || !await _signInManager.CanSignInAsync(user))
                return ForbidWithError(OpenIddictConstants.Errors.InvalidGrant, "The user cannot sign in.");

            var principal = await _signInManager.CreateUserPrincipalAsync(user);
            principal.Identities.First().SetClaim(OpenIddictConstants.Claims.Subject, user.Id.ToString());
            principal.SetScopes(request.GetScopes());

            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        private async Task<IActionResult> HandleExchangeAuthCodeFlow()
        {
            var result = await _mediator.Send(new ExchangeAuthCodeCommand());
            return result.IsSuccess
                ? SignIn(result.Principal!, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)
                : Forbid(result.ErrorProperties!, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }
    }
}