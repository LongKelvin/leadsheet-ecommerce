using MediatR;

using UserService.Contracts.Auth;

namespace UserService.Application.Features.Auth.Commands
{
    public record UpdateUserProfileCommand(string UserId, string Email, string Username, string DisplayName, string? PhoneNumber) : IRequest<AuthResponse>;
}