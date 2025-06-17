using MediatR;
using UserService.Contracts.Auth;

namespace UserService.Application.Auth.Commands
{
    public record UpdateUserProfileCommand(string UserId, string Email, string Username, string DisplayName, string? PhoneNumber) : IRequest<AuthResponse>;
}