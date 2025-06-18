// Ignore Spelling: Auth

using MediatR;

using UserService.Contracts.Auth;

namespace UserService.Application.Auth.Commands
{
    public record RegisterUserCommand(
        string Email,
        string UserName,
        string Password,
        string ConfirmPassword,
        string? DisplayName,
        string FirstName,
        string LastName)
    : IRequest<AuthResponse>;
}