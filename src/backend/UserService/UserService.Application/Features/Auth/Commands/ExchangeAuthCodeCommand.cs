// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Common.Models.Auth;

namespace UserService.Application.Features.Auth.Commands
{
    public class ExchangeAuthCodeCommand : IRequest<AuthenticationResult>
    {
    }
}
