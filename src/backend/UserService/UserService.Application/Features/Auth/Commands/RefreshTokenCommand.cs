// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Features.Auth.DTOs;
using UserService.Contracts.Auth;

namespace UserService.Application.Features.Auth.Commands
{
    public record RefreshTokenCommand(string RefreshToken) : IRequest<TokenResponse>;
}
