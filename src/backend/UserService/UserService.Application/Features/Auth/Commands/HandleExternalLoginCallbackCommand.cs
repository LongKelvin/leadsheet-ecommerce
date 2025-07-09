// Ignore Spelling: Auth

using MediatR;

using OpenIddict.Abstractions;

using UserService.Application.Common.Models.Auth;

namespace UserService.Application.Features.Auth.Commands
{
    /// <summary>
    /// Represents the command to process the callback from an external authentication provider.
    /// This includes finding or creating a local user and preparing a principal for sign-in.
    /// </summary>
    public class HandleExternalLoginCallbackCommand : IRequest<AuthenticationResult>
    {
        /// <summary>
        /// The scopes that were originally requested by the client in the /authorize request.
        /// These must be attached to the final principal.
        /// </summary>
        public required IEnumerable<string> Scopes { get; set; }

        public OpenIddictRequest? OriginalRequest { get; set; }
    }
}
