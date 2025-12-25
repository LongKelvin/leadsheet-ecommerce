// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Common.Models;

namespace UserService.Application.Features.Auth.Commands
{
    public record ConfirmEmailCommand(string UserId, string Token) : IRequest<Result>;
}
