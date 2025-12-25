using MediatR;
using UserService.Application.Features.Users.DTOs;

namespace UserService.Application.Features.Users.Commands;

/// <summary>
/// Command to create a guest user for anonymous purchases.
/// Guest users can complete purchases but cannot login until converted to full account.
/// </summary>
public sealed class CreateGuestUserCommand : IRequest<CreateGuestUserResponse>
{
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
}
