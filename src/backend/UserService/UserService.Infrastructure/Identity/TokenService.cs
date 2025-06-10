using System.Security.Claims;

using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

using OpenIddict.Abstractions;

using UserService.Application.Interfaces;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace UserService.Infrastructure.Identity
{
    public class TokenService : ITokenService
    {
        private readonly IOpenIddictTokenManager _tokenManager;
        private readonly IOpenIddictApplicationManager _applicationManager;
        private readonly IConfiguration _configuration;

        public TokenService(IOpenIddictTokenManager tokenManager, IOpenIddictApplicationManager appManager, IConfiguration configuration)
        {
            _tokenManager = tokenManager;
            _applicationManager = appManager;
            _configuration = configuration;
        }

        public async Task<AuthResponse> GenerateTokenAsync(User user)
        {
            var claims = new List<Claim>
        {
            new(Claims.Email, user.Email!),
            new(Claims.Name, user.UserName!),
        };

            var identity = new ClaimsIdentity(claims,
                authenticationType: TokenValidationParameters.DefaultAuthenticationType,
                nameType: Claims.Name,
                roleType: Claims.Role);

            var principal = new ClaimsPrincipal(identity);

            //var token = await OpenIddictServerAspNetCoreDefaults.CreateAccessTokenAsync(principal);

            var expires = DateTime.UtcNow.AddMinutes(60); // adjust as needed

            return new AuthResponse("test", expires);
        }
    }
}