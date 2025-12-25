// Ignore Spelling: Oidc

using System.Web;

using UserService.Application.Common.Models.ExternalAuth;

namespace UserService.Api.Extensions
{
    public static class UrlExtensions
    {
        public static string ToOidcErrorRedirect(
            this OriginalRequestData requestData,
            string error,
            string? errorDescription = null)
        {
            var query = HttpUtility.ParseQueryString(string.Empty);
            query["error"] = error;

            if (!string.IsNullOrEmpty(errorDescription))
                query["error_description"] = errorDescription;

            if (!string.IsNullOrEmpty(requestData.State))
                query["state"] = requestData.State;

            var separator = requestData!.RedirectUri!.Contains('?') ? "&" : "?";
            return requestData.RedirectUri + separator + query;
        }

        public static string ToOidcAccessDeniedRedirect(
            this OriginalRequestData requestData,
            string? message = null)
        {
            return requestData.ToOidcErrorRedirect("access_denied", message);
        }

        public static string ToOidcInvalidRequestRedirect(
            this OriginalRequestData requestData,
            string? message = null)
        {
            return requestData.ToOidcErrorRedirect("invalid_request", message);
        }

        public static string ToOidcServerErrorRedirect(
            this OriginalRequestData requestData,
            string? message = null)
        {
            return requestData.ToOidcErrorRedirect("server_error", message);
        }
    }
}