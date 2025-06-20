// Ignore Spelling: Auth

using MediatR;

using UserService.Application.Common.Models;

namespace UserService.Application.Features.Auth.Commands
{
    public record ResetPasswordCommand(
       string Email,
       string Token,
       string NewPassword,
       string ConfirmNewPassword
   ) : IRequest<Result>;
}
