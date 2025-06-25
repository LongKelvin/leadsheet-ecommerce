// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.DTOs;
using UserService.Domain.Enums;

namespace UserService.Application.Features.Auth.Commands
{
    public record RegisterUserCommand(
        string Email,
        string UserName,
        string Password,
        string ConfirmPassword,
        string FirstName,
        string LastName,
        UserType UserType = UserType.Member)
    : IRequest<Result<UserDto>>;
}