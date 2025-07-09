// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Authentication;

using UserService.Application.Common.Models.Auth;
using UserService.Application.Features.Auth.Commands;

namespace UserService.Application.Features.Auth.Handlers
{
    public class ChallengeExternalProviderCommandHandler : IRequestHandler<ChallengeExternalProviderCommand, AuthenticationResult>
    {
        public Task<AuthenticationResult> Handle(ChallengeExternalProviderCommand request, CancellationToken cancellationToken)
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = request.ReturnUrl,
            };

            // Return a success result specifically designed for issuing a challenge.
            // The controller will use the Provider and AuthenticationProperties from this result.
            var result = AuthenticationResult.SuccessChallenge(request.Provider, properties);

            return Task.FromResult(result);
        }
    }
}