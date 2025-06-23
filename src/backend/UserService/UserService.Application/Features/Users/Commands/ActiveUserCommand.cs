using MediatR;

using UserService.Application.Common.Models;

namespace UserService.Application.Features.Users.Commands
{
    public record ActivateUserCommand(Guid UserIdToActivate) : IRequest<Result>;
}
