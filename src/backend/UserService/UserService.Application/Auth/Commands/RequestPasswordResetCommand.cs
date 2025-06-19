// Ignore Spelling: Auth

using MediatR;

using UserService.Contracts.Auth;

namespace UserService.Application.Auth.Commands
{
    public class RequestPasswordResetCommand : IRequest<AuthResponse<string>>
    {
        public string Email { get; set; } = string.Empty;
    }
}
