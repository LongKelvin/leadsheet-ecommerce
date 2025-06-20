// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;

using UserService.Application.Features.Auth.Commands;
using UserService.Application.Helpers;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers
{
    public class ResetPasswordHandler(UserManager<ApplicationUser> userManager) : IRequestHandler<ResetPasswordCommand, AuthResponse<string>>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;

        public async Task<AuthResponse<string>> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
        {
            if (!ValidationHelpers.IsValidPassword(request.NewPassword))
                return AuthResponse<string>.Fail("InvalidPassword", "Password is too weak");

            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user is null)
                return AuthResponse<string>.Ok("Password reset completed."); // Silent success

            var result = await _userManager.ResetPasswordAsync(user, request.ResetToken, request.NewPassword);
            if (!result.Succeeded)
            {
                var error = result.Errors.FirstOrDefault();
                return AuthResponse<string>.Fail(error?.Code ?? "ResetFailed", error?.Description ?? "Reset failed");
            }

            return AuthResponse<string>.Ok("Password reset successfully");
        }
    }

}
