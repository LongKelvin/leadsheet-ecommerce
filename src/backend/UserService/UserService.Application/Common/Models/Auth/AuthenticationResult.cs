// Ignore Spelling: Auth

using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;

using OpenIddict.Server.AspNetCore;

namespace UserService.Application.Common.Models.Auth
{
    /// <summary>
    /// Represents the outcome of an authentication or token exchange operation.
    /// This object is returned from CQRS handlers to the controller layer.
    /// </summary>
    public class AuthenticationResult
    {
        /// <summary>
        /// Gets a value indicating whether the operation was successful.
        /// </summary>
        public bool IsSuccess { get; }

        /// <summary>
        /// Gets the authenticated ClaimsPrincipal. This is non-null only on success.
        /// The controller will use this principal to issue tokens via SignIn().
        /// </summary>
        public ClaimsPrincipal? Principal { get; }

        /// <summary>
        /// Gets the AuthenticationProperties containing error details. This is non-null only on failure.
        /// The controller will use these properties to return a Forbid() result.
        /// </summary>
        public AuthenticationProperties? ErrorProperties { get; }

        /// <summary>
        /// Gets the name of the external provider (e.g., "Google", "Microsoft").
        /// This is used by the controller to issue a Challenge() result.
        /// </summary>
        public string? Provider { get; }

        /// <summary>
        /// Gets the AuthenticationProperties for an external provider challenge.
        /// Contains the RedirectUri for the provider's callback.
        /// </summary>
        public AuthenticationProperties? AuthenticationProperties { get; }

        /// <summary>
        /// Gets a simple error message string for non-OIDC-standard error responses (e.g., BadRequest).
        /// </summary>
        public string? Error { get; }

        /// <summary>
        /// Private constructor to enforce creation via static factory methods.
        /// </summary>
        private AuthenticationResult(
            bool isSuccess,
            ClaimsPrincipal? principal = null,
            AuthenticationProperties? errorProperties = null,
            string? provider = null,
            AuthenticationProperties? authenticationProperties = null,
            string? error = null)
        {
            IsSuccess = isSuccess;
            Principal = principal;
            ErrorProperties = errorProperties;
            Provider = provider;
            AuthenticationProperties = authenticationProperties;
            Error = error;
        }

        /// <summary>
        /// Creates a success result containing the principal to be signed in.
        /// </summary>
        /// <param name="principal">The validated ClaimsPrincipal for the user.</param>
        /// <returns>A successful AuthenticationResult.</returns>
        public static AuthenticationResult Success(ClaimsPrincipal principal)
        {
            return new AuthenticationResult(true, principal: principal);
        }

        /// <summary>
        /// Creates a success result for an external provider challenge.
        /// </summary>
        /// <param name="provider">The name of the external provider (e.g., "Google").</param>
        /// <param name="properties">The AuthenticationProperties containing the callback RedirectUri.</param>
        /// <returns>A successful AuthenticationResult for issuing a challenge.</returns>
        public static AuthenticationResult SuccessChallenge(string provider, AuthenticationProperties properties)
        {
            return new AuthenticationResult(true, provider: provider, authenticationProperties: properties);
        }

        /// <summary>
        /// Creates a failure result with OIDC-compliant error details.
        /// </summary>
        /// <param name="error">The OIDC error code (e.g., OpenIddictConstants.Errors.InvalidGrant).</param>
        /// <param name="errorDescription">A description of the error.</param>
        /// <returns>A failure AuthenticationResult.</returns>
        public static AuthenticationResult Failure(string error, string errorDescription)
        {
            var properties = new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = errorDescription
            });

            return new AuthenticationResult(false, errorProperties: properties);
        }

        /// <summary>
        /// Creates a simple failure result with a basic error message.
        /// Used for cases that return a generic BadRequest instead of a formal OIDC Forbid result.
        /// </summary>
        /// <param name="errorMessage">The error message to return.</param>
        /// <returns>A failure AuthenticationResult.</returns>
        public static AuthenticationResult Failure(string errorMessage)
        {
            return new AuthenticationResult(false, error: errorMessage);
        }
    }
}