using System.Security.Claims;
using System.Text.Json;

using MediatR;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Distributed;

using OpenIddict.Abstractions;

using UserService.Application.Common.Models.ExternalAuth;
using UserService.Application.Common.Models.Token;
using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Features.Auth.Handlers;

public class HandleExternalCallbackCommandHandler(IUserRepository userRepository, IDistributedCache cache) : IRequestHandler<HandleExternalCallbackCommand, CallbackResult>
{
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IDistributedCache _cache = cache;

    public async Task<CallbackResult> Handle(HandleExternalCallbackCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var authScheme = request.Provider.ToLower() switch
            {
                "google" => "Google",
                _ => null
            };

            if (authScheme == null)
            {
                return new CallbackResult
                {
                    IsSuccess = false,
                    Error = new TokenErrorResponse
                    {
                        Error = OpenIddictConstants.Errors.InvalidRequest,
                        ErrorDescription = "Unsupported provider."
                    }
                };
            }

            var authResult = await request.HttpContext.AuthenticateAsync(authScheme);
            if (!authResult.Succeeded)
            {
                return new CallbackResult
                {
                    IsSuccess = false,
                    Error = new TokenErrorResponse
                    {
                        Error = OpenIddictConstants.Errors.AccessDenied,
                        ErrorDescription = $"{request.Provider} authentication failed."
                    }
                };
            }

            var email = authResult.Principal.FindFirst(ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(email))
            {
                return new CallbackResult
                {
                    IsSuccess = false,
                    Error = new TokenErrorResponse
                    {
                        Error = OpenIddictConstants.Errors.InvalidGrant,
                        ErrorDescription = "Email not provided by provider."
                    }
                };
            }

            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };
                await _userRepository.AddAsync(user);
            }

            var createdUser = await _userRepository.GetByEmailAsync(email);

            var principal = new ClaimsPrincipal(new ClaimsIdentity(authScheme));
            principal.Identities.First().AddClaim(new Claim(OpenIddictConstants.Claims.Subject, createdUser!.Id.ToString()));
            principal.Identities.First().AddClaim(new Claim(OpenIddictConstants.Claims.Email, user.Email!));
            principal.Identities.First().AddClaim(new Claim(OpenIddictConstants.Claims.Name, user.UserName ?? email));

            var requestData = await _cache.GetStringAsync($"oidc_request_{request.State}", cancellationToken);
            if (string.IsNullOrEmpty(requestData))
            {
                return new CallbackResult
                {
                    IsSuccess = false,
                    Error = new TokenErrorResponse
                    {
                        Error = OpenIddictConstants.Errors.InvalidRequest,
                        ErrorDescription = "The authorization request cannot be retrieved."
                    }
                };
            }

            var originalRequest = JsonSerializer.Deserialize<OriginalRequestData>(requestData);
            await _cache.RemoveAsync($"oidc_request_{request.State}", cancellationToken);

            var code = Guid.NewGuid().ToString();
            await _cache.SetStringAsync($"auth_code_{code}", JsonSerializer.Serialize(new AuthorizationCodeData
            {
                UserId = createdUser!.Id.ToString(),
                Email = user.Email,
                Name = user.UserName ?? email,
                Scopes = [.. originalRequest!.Scope!.Split(' ')]
            }), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            }, cancellationToken);

            var uriBuilder = new UriBuilder(originalRequest!.RedirectUri!);

            // Parse existing query parameters (if any)
            var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uriBuilder.Query);

            // Create a dictionary to hold new query params, starting from existing ones
            var newQueryParams = new Dictionary<string, string>();

            foreach (var kvp in query)
            {
                // ParseQuery returns StringValues, we want the first value only
                newQueryParams[kvp.Key] = kvp.Value.ToString();
            }

            // Add or update code and state
            newQueryParams["code"] = code;

            if (!string.IsNullOrEmpty(originalRequest.State))
            {
                newQueryParams["state"] = originalRequest.State!;
            }

            // Now build the new query string with all parameters properly encoded
            var newQueryString = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(string.Empty, newQueryParams);

            // Set the new query string on UriBuilder
            uriBuilder.Query = newQueryString.TrimStart('?');

            return new CallbackResult
            {
                IsSuccess = true,
                RedirectUrl = uriBuilder.ToString()
            };
        }
        catch (Exception ex)
        {
            return new CallbackResult
            {
                IsSuccess = false,
                Error = new TokenErrorResponse
                {
                    Error = OpenIddictConstants.Errors.ServerError,
                    ErrorDescription = $"An error occurred during {request.Provider} authentication: {ex.Message}"
                }
            };
        }
    }
}