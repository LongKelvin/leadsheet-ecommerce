using MediatR;

using Microsoft.Extensions.Caching.Distributed;

using OpenIddict.Abstractions;

using System.Security.Claims;
using System.Text.Json;

using UserService.Application.Common.Models.ExternalAuth;
using UserService.Application.Common.Models.Token;
using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Features.Auth.Handlers
{
    public class ExchangeAuthorizationCodeCommandHandler(IUserRepository userRepository, IDistributedCache cache) : IRequestHandler<ExchangeAuthorizationCodeCommand, TokenExchangeResult>
    {
        private readonly IUserRepository _userRepository = userRepository;
        private readonly IDistributedCache _cache = cache;

        public async Task<TokenExchangeResult> Handle(ExchangeAuthorizationCodeCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var authData = await _cache.GetStringAsync($"auth_code_{request.Code}", cancellationToken);
                if (string.IsNullOrEmpty(authData))
                {
                    return new TokenExchangeResult
                    {
                        IsSuccess = false,
                        Error = new TokenErrorResponse
                        {
                            Error = OpenIddictConstants.Errors.InvalidGrant,
                            ErrorDescription = "The authorization code is invalid or expired."
                        }
                    };
                }

                var data = JsonSerializer.Deserialize<AuthorizationCodeData>(authData);
                await _cache.RemoveAsync($"auth_code_{request.Code}", cancellationToken);

                var user = await _userRepository.GetByEmailAsync(data!.Email!);
                if (user is null)
                {
                    return new TokenExchangeResult
                    {
                        IsSuccess = false,
                        Error = new TokenErrorResponse
                        {
                            Error = OpenIddictConstants.Errors.InvalidGrant,
                            ErrorDescription = "User not found."
                        }
                    };
                }

                var principal = new ClaimsPrincipal(new ClaimsIdentity("OpenIddict"));
                principal.Identities.First().AddClaim(new Claim(OpenIddictConstants.Claims.Subject, user.Id.ToString()));
                principal.Identities.First().AddClaim(new Claim(OpenIddictConstants.Claims.Email, user.Email!));
                principal.Identities.First().AddClaim(new Claim(OpenIddictConstants.Claims.Name, user.UserName ?? user.Email!));
                principal.SetScopes(request.Scopes);

                return new TokenExchangeResult
                {
                    IsSuccess = true,
                    Principal = principal
                };
            }
            catch (Exception ex)
            {
                return new TokenExchangeResult
                {
                    IsSuccess = false,
                    Error = new TokenErrorResponse
                    {
                        Error = OpenIddictConstants.Errors.ServerError,
                        ErrorDescription = $"An error occurred during authorization code exchange: {ex.Message}"
                    }
                };
            }
        }
    }
}