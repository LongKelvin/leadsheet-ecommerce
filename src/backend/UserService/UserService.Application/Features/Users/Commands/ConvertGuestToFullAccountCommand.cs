using MediatR;
using UserService.Application.Features.Users.DTOs;

namespace UserService.Application.Features.Users.Commands;

/// <summary>
/// Command to convert a guest user account to a full account with password.
/// </summary>
public sealed class ConvertGuestToFullAccountCommand : IRequest<ConvertGuestToFullAccountResponse>
{
    public Guid UserId { get; set; }
    public string Password { get; set; } = string.Empty;
}
