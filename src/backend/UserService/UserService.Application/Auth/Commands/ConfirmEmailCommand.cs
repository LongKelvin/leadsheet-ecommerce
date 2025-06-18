// Ignore Spelling: Auth

using MediatR;

using UserService.Contracts.Auth;

namespace UserService.Application.Auth.Commands
{
    public record ConfirmEmailCommand(string UserId, string Token) : IRequest<AuthResponse>;
}
