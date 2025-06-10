// Ignore Spelling: Auth

using MediatR;

using UserService.Contracts.Auth;

namespace UserService.Application.Auth.Commands
{
    public record LoginUserCommand(string Email, string Password)
     : IRequest<AuthResponse>;
}