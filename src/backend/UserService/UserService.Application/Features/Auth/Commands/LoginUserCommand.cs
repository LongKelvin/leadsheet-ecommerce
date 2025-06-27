// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.DTOs;

namespace UserService.Application.Features.Auth.Commands
{
    public record LoginUserCommand(string EmailOrUserName, string Password)
     : IRequest<Result<UserDto>>;
}