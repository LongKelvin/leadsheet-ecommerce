// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Auth.Handlers
{
    public class ChangePasswordCommandHandler(
        UserManager<ApplicationUser> userManager,
        ILogger<ChangePasswordCommandHandler> logger) : IRequestHandler<ChangePasswordCommand, Result>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly ILogger<ChangePasswordCommandHandler> _logger = logger;

        public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());
            if (user == null)
            {
                _logger.LogWarning("Change password attempt for non-existent user ID: {UserId}", request.UserId);
                return Result.Failure("User not found.", "USER_NOT_FOUND");
            }

            var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogWarning("Change password failed for user {UserId}: {Errors}", request.UserId, errors);
                return Result.Failure(errors, "CHANGE_PASSWORD_FAILED");
            }

            await _userManager.UpdateAsync(user);

            _logger.LogInformation("Password changed successfully for user {UserId}", request.UserId);
            return Result.Success();
        }
    }
}
