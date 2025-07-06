using MediatR;

using Microsoft.AspNetCore.Http;

using UserService.Application.Common.Models.ExternalAuth;

namespace UserService.Application.Features.Auth.Commands
{
    public class HandleExternalCallbackCommand : IRequest<CallbackResult>
    {
        public string Provider { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public HttpContext HttpContext { get; set; } = null!;
    }
}