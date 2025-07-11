// Ignore Spelling: Auth

using System.Security.Claims;

using MediatR;

using Microsoft.AspNetCore.Authentication;

using UserService.Application.Common.Models.Token;

namespace UserService.Application.Features.Auth.Commands
{
    public class GoogleLoginCommand : IRequest<GoogleLoginResult>
    {
        public AuthenticateResult AuthenticationResult { get; set; } = null!;
        public string? ReturnUrl { get; set; }
    }

    public class GoogleLoginResult
    {
        public bool Succeeded { get; set; }
        public ClaimsPrincipal? Principal { get; set; }
        public TokenErrorResponse? Error { get; set; }
    }
}
