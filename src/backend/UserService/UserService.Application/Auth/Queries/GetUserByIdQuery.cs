using MediatR;
using UserService.Contracts.Auth;

namespace UserService.Application.Auth.Queries
{
    public record GetUserByIdQuery(string UserId) : IRequest<UserProfileResponse>;
}