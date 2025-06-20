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
        UserType UserType,
        string FirstName,
        string LastName)
    : IRequest<Result<UserDto>>;
}