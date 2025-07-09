// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

using UserService.Application.Common.Models.Auth;
using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Auth.Handlers
{
    public class ExchangeAuthCodeCommandHandler(IHttpContextAccessor httpContextAccessor, SignInManager<ApplicationUser> signInManager) : IRequestHandler<ExchangeAuthCodeCommand, AuthenticationResult>
    {
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly SignInManager<ApplicationUser> _signInManager = signInManager;

        public async Task<AuthenticationResult> Handle(ExchangeAuthCodeCommand request, CancellationToken cancellationToken)
        {
            var httpContext = _httpContextAccessor.HttpContext ??
                throw new InvalidOperationException("HttpContext is not available to the handler.");

            var authenticateResult = await httpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

            if (!authenticateResult.Succeeded)
            {
                // This indicates the authorization code was invalid or expired,
                // which should have been caught by the middle-ware. This is a safeguard.
                return AuthenticationResult.Failure(
                    error: OpenIddictConstants.Errors.InvalidGrant,
                    errorDescription: "The authorization code is invalid or has expired."
                );
            }

            var user = await _signInManager.ValidateSecurityStampAsync(authenticateResult.Principal);
            if (user == null)
            {
                return AuthenticationResult.Failure(
                    error: OpenIddictConstants.Errors.InvalidGrant,
                    errorDescription: "The user is no longer allowed to sign in."
                );
            }

            return AuthenticationResult.Success(authenticateResult.Principal);
        }
    }
}