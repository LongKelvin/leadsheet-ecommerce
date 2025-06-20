// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Common.Models;

namespace UserService.Application.Features.Auth.Commands
{
    public record LoginUserCommand(string EmailOrUserName, string Password)
     : IRequest<Result>;
}