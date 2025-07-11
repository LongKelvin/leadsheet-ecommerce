// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Common.Models.Auth;

namespace UserService.Application.Features.Auth.Commands
{
    /// <summary>
    /// Represents the command to initiate a challenge to an external authentication provider.
    /// </summary>
    public class ChallengeExternalProviderCommand : IRequest<AuthenticationResult>
    {
        /// <summary>
        /// The name of the external provider to challenge (e.g., "Google", "Microsoft").
        /// </summary>
        public required string Provider { get; set; }

        /// <summary>
        /// The URL on this server where the external provider should redirect back to after authentication.
        /// This is typically the 'ExternalLoginCallback' action.
        /// </summary>
        public required string ReturnUrl { get; set; }
    }
}
