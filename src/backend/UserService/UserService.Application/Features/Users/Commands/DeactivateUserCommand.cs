using MediatR;

using UserService.Application.Common.Models;

namespace UserService.Application.Features.Users.Commands
{
    public record DeactivateUserCommand(Guid UserIdToDeactivate, string Reason) : IRequest<Result>;
}

