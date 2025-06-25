using MediatR;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.DTOs;

namespace UserService.Application.Features.Users.Queries
{
    public record GetUserByIdQuery(Guid UserId) : IRequest<Result<UserDto>>;
}
