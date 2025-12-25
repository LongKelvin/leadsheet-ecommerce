// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Features.Auth.DTOs;

namespace UserService.Application.Features.Auth.Commands
{
    public record RefreshTokenCommand(string RefreshToken) : IRequest<TokenResponseDto>;
}
