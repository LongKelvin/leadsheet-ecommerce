using MediatR;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;

using OpenIddict.Abstractions;

using System.Text.Json;

using UserService.Application.Common.Models.ExternalAuth;
using UserService.Application.Common.Models.Token;
using UserService.Application.Features.Auth.Commands;

using ConfigurationExtensions = UserService.Application.Extensions.ConfigurationExtensions;

namespace UserService.Application.Features.Auth.Handlers
{
    public class AuthorizeExternalProviderCommandHandler(IConfiguration configuration, IDistributedCache cache) : IRequestHandler<AuthorizeExternalProviderCommand, AuthorizeResult>
    {
        private readonly IConfiguration _configuration = configuration;
        private readonly IDistributedCache _cache = cache;

        public async Task<AuthorizeResult> Handle(AuthorizeExternalProviderCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var provider = request.Provider.ToLower();

                // Currently only Google is supported
                var authScheme = provider == "google" ? "Google" : null;

                if (authScheme == null)
                {
                    return new AuthorizeResult
                    {
                        IsSuccess = false,
                        Error = new TokenErrorResponse
                        {
                            Error = OpenIddictConstants.Errors.InvalidRequest,
                            ErrorDescription = "Unsupported provider."
                        }
                    };
                }

                // Read env var keys from config
                var clientId = ConfigurationExtensions.GetMappedEnvSecret(
                    _configuration,
                    $"Authentication:{provider}:ClientId");

                if (string.IsNullOrEmpty(clientId))
                {
                    return new AuthorizeResult
                    {
                        IsSuccess = false,
                        Error = new TokenErrorResponse
                        {
                            Error = OpenIddictConstants.Errors.InvalidRequest,
                            ErrorDescription = "Client ID not configured for provider."
                        }
                    };
                }

                var state = Guid.NewGuid().ToString();
                await _cache.SetStringAsync($"oidc_request_{state}", JsonSerializer.Serialize(new OriginalRequestData
                {
                    RedirectUri = request.RedirectUri,
                    Scope = request.Scope,
                    State = request.State,
                    ResponseType = request.ResponseType,
                    CodeChallenge = request.CodeChallenge,
                    CodeChallengeMethod = request.CodeChallengeMethod
                }), new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                }, cancellationToken);

                var properties = new AuthenticationProperties
                {
                    RedirectUri = $"/connect/{provider}/callback?state={state}",
                    Items = { ["scheme"] = authScheme }
                };

                return new AuthorizeResult
                {
                    IsSuccess = true,
                    AuthenticationProperties = properties,
                    AuthenticationScheme = authScheme
                };
            }
            catch (Exception ex)
            {
                return new AuthorizeResult
                {
                    IsSuccess = false,
                    Error = new TokenErrorResponse
                    {
                        Error = OpenIddictConstants.Errors.ServerError,
                        ErrorDescription = $"An error occurred during authorization: {ex.Message}"
                    }
                };
            }
        }
    }
}