// Ignore Spelling: Iddict

using Microsoft.AspNetCore.Http.Extensions;

using UserService.Application.Common.Models.ExternalAuth;

namespace UserService.Api.Extensions
{
    public static class OpenIddictRequestExtensions
    {
        public static string BuildAuthorizeUrl(this OriginalRequestData requestData, string correlationId)
        {
            var query = new QueryBuilder
            {
                { "correlationId", correlationId },
                { "client_id", requestData.ClientId! },
                { "redirect_uri", requestData.RedirectUri! },
                { "response_type", requestData.ResponseType! },
                { "scope", requestData.Scope! },
                { "state", requestData.State! },
                { "code_challenge", requestData.CodeChallenge! },
                { "code_challenge_method", requestData.CodeChallengeMethod! }
            };

            return "/connect/authorize" + query.ToQueryString();
        }
    }
}
