// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;

using UserService.Application.Features.Auth.Commands;
using UserService.Application.Helpers;
using UserService.Contracts.Auth;
using UserService.Domain.Entities;

namespace UserService.Application.Auth.Handlers
{
    public class ChangePasswordHandler(UserManager<ApplicationUser> userManager) : IRequestHandler<ChangePasswordCommand, AuthResponse<string>>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;

        public async Task<AuthResponse<string>> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
        {
            if (!ValidationHelpers.IsValidPassword(request.NewPassword))
                return AuthResponse<string>.Fail("InvalidPassword", "Password must include uppercase, lowercase, number, and symbol.");

            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user is null)
                return AuthResponse<string>.Fail("UserNotFound", "User not found");

            var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
            {
                var error = result.Errors.FirstOrDefault();
                return AuthResponse<string>.Fail(error?.Code ?? "ChangeFailed", error?.Description ?? "Change password failed");
            }

            return AuthResponse<string>.Ok("Password changed successfully");
        }
    }
}
