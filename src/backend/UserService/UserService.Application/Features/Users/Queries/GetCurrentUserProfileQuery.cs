using MediatR;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.DTOs;

namespace UserService.Application.Features.Users.Queries
{
    public record GetCurrentUserProfileQuery(Guid UserId) : IRequest<Result<UserProfileDto>>;
}

