using System.Security.Claims;

using UserService.Application.Common.Models.Auth;

namespace UserService.Api.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static ClaimData[] ToClaimData(this ClaimsPrincipal principal) =>
            [.. principal.Claims.Select(c => new ClaimData { Type = c.Type, Value = c.Value })];
    }
}