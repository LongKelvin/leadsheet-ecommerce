using MediatR;

using UserService.Application.Common.Models;

namespace UserService.Application.Features.Auth.Commands
{
    /// <summary>
    /// Command to request email confirmation to be sent to a user.
    /// This can be used for resending confirmation emails.
    /// </summary>
    public class RequestEmailConfirmationCommand : IRequest<Result<bool>>
    {
        public Guid UserId { get; set; }
        public string? Email { get; set; } // Optional - if not provided, will use user's current email
    }
}