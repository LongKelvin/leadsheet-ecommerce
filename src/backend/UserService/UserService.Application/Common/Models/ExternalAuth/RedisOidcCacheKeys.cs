// Ignore Spelling: Auth Oidc

namespace UserService.Application.Common.Models.ExternalAuth
{
    public static class RedisOidcCacheKeys
    {
        public static string OidcRequest(string id) => $"oidc_request_{id}";

        public static string OidcCompletion(string id) => $"oidc_completion_{id}";

        public static string OidcState(string state) => $"oidc-state:{state}";
    }
}
