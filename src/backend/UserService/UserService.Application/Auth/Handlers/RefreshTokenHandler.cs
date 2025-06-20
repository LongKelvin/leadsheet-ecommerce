// Ignore Spelling: Auth

using MediatR;

using Microsoft.Extensions.Logging;

using UserService.Application.Features.Auth.Commands;
using UserService.Application.Features.Auth.DTOs;
using UserService.Contracts.Auth;

namespace UserService.Application.Auth.Handlers
{
    public class RefreshTokenHandler(ILogger<RefreshTokenHandler> logger) : IRequestHandler<RefreshTokenCommand, TokenResponse>
    {
        private readonly ILogger<RefreshTokenHandler> _logger = logger;

        public async Task<TokenResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Processing refresh token request");
            // OpenIddict validates the refresh token in ConnectController
            return new TokenResponse
            {
                AccessToken = "generated_by_openiddict",
                RefreshToken = "generated_by_openiddict",
                ExpiresIn = 3600
            };
        }
    }
}
