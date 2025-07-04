// Ignore Spelling: Auth

using System.Security.Claims;

using MediatR;

using Microsoft.AspNetCore.Identity;

using OpenIddict.Abstractions;

using UserService.Application.Common.Models.Token;
using UserService.Application.Extensions;
using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Auth.Handlers
{
    public class GoogleLoginCommandHandler(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager) : IRequestHandler<GoogleLoginCommand, GoogleLoginResult>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly SignInManager<ApplicationUser> _signInManager = signInManager;

        public async Task<GoogleLoginResult> Handle(GoogleLoginCommand request, CancellationToken cancellationToken)
        {
            var result = request.AuthenticationResult;
            if (!result.Succeeded || result.Principal == null)
            {
                return new GoogleLoginResult
                {
                    Succeeded = false,
                    Error = new TokenErrorResponse
                    {
                        Error = OpenIddictConstants.Errors.InvalidGrant,
                        ErrorDescription = "External authentication failed."
                    }
                };
            }

            var email = result.Principal.FindFirstValue(ClaimTypes.Email);
            var name = result.Principal.FindFirstValue(ClaimTypes.Name);
            var providerKey = result.Principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(providerKey))
            {
                return new GoogleLoginResult
                {
                    Succeeded = false,
                    Error = new TokenErrorResponse
                    {
                        Error = OpenIddictConstants.Errors.InvalidGrant,
                        ErrorDescription = "Email or provider key not found in external login."
                    }
                };
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    DisplayName = name ?? email
                };

                var createResult = await _userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    return new GoogleLoginResult
                    {
                        Succeeded = false,
                        Error = new TokenErrorResponse
                        {
                            Error = OpenIddictConstants.Errors.ServerError,
                            ErrorDescription = $"Failed to create user: {createResult.Errors.ToSingleString()}"
                        }
                    };
                }

                var loginInfo = new UserLoginInfo("Google", providerKey, "Google");
                var addLoginResult = await _userManager.AddLoginAsync(user, loginInfo);
                if (!addLoginResult.Succeeded)
                {
                    return new GoogleLoginResult
                    {
                        Succeeded = false,
                        Error = new TokenErrorResponse
                        {
                            Error = OpenIddictConstants.Errors.ServerError,
                            ErrorDescription = $"Failed to link Google login: {addLoginResult.Errors.ToSingleString()}"
                        }
                    };
                }
            }
            else
            {
                var existingLogins = await _userManager.GetLoginsAsync(user);
                if (!existingLogins.Any(l => l.LoginProvider == "Google" && l.ProviderKey == providerKey))
                {
                    var loginInfo = new UserLoginInfo("Google", providerKey, "Google");
                    var addLoginResult = await _userManager.AddLoginAsync(user, loginInfo);
                    if (!addLoginResult.Succeeded)
                    {
                        return new GoogleLoginResult
                        {
                            Succeeded = false,
                            Error = new TokenErrorResponse
                            {
                                Error = OpenIddictConstants.Errors.ServerError,
                                ErrorDescription = $"Failed to link Google login: {addLoginResult.Errors.ToSingleString()}"
                            }
                        };
                    }
                }
            }

            var principal = await _signInManager.CreateUserPrincipalAsync(user);

            principal.SetScopes(OpenIddictConstants.Scopes.OpenId,
                OpenIddictConstants.Scopes.Email,
                OpenIddictConstants.Scopes.Profile);

            principal.Identities.First().SetClaim(
                OpenIddictConstants.Claims.Subject, user.Id.ToString());
            principal.SetClaim(OpenIddictConstants.Claims.Email, user.Email);
            principal.SetClaim(OpenIddictConstants.Claims.Name, user.DisplayName ?? user.UserName);

            return new GoogleLoginResult
            {
                Succeeded = true,
                Principal = principal
            };
        }
    }
}