using MediatR;

using Microsoft.AspNetCore.Http;

using UserService.Application.Common.Models.ExternalAuth;

namespace UserService.Application.Features.Auth.Commands
{
    public class ExchangeAuthorizationCodeCommand : IRequest<TokenExchangeResult>
    {
        public string Code { get; set; } = string.Empty;
        public List<string> Scopes { get; set; } = [];
        public HttpContext HttpContext { get; set; } = null!;
    }
}