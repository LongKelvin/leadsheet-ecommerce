// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Auth.Commands;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Auth.Handlers
{
    public class ResetPasswordCommandHandler(
        UserManager<ApplicationUser> userManager,
        ILogger<ResetPasswordCommandHandler> logger) : IRequestHandler<ResetPasswordCommand, Result>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly ILogger<ResetPasswordCommandHandler> _logger = logger;

        public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                _logger.LogWarning("Password reset attempt for non-existent email: {Email}", request.Email);
                return Result.Failure("Password reset failed. Invalid request.", "PASSWORD_RESET_FAILED");
            }

            var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogWarning("Password reset failed for user {Email}: {Errors}", request.Email, errors);
                return Result.Failure(errors, "PASSWORD_RESET_FAILED");
            }

            await _userManager.UpdateAsync(user);

            _logger.LogInformation("Password reset successfully for user {Email}", request.Email);
            return Result.Success();
        }
    }
}