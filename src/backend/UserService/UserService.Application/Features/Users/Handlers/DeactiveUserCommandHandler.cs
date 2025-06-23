// Ignore Spelling: Deactive

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.Commands;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Users.Handlers
{
    public class DeactiveUserCommandHandler(
        UserManager<ApplicationUser> _userManager,
        ILogger<DeactivateUserCommand> _logger) : IRequestHandler<DeactivateUserCommand, Result>
    {
        public async Task<Result> Handle(DeactivateUserCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(request.Reason))
                throw new ArgumentNullException(nameof(request.Reason));

            var userToDeactive = await _userManager.FindByIdAsync(request.UserIdToDeactivate.ToString());

            if (userToDeactive == null)
            {
                _logger.LogWarning("User not found with ID: {UserId}", request.UserIdToDeactivate);
                return Result.Failure("User not found.", "USER_NOT_FOUND");
            }

            // Deactive user

            if (userToDeactive.IsActive())
                userToDeactive.Deactivate();

            var result = await _userManager.UpdateAsync(userToDeactive);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogWarning("User deactivate failed for {UserId}: {Errors}", request.UserIdToDeactivate, errors);
                return Result.Failure(errors, "USER_ACTIVE_FAILED");
            }

            _logger.LogInformation("User de-active successfully for {UserId}", request.UserIdToDeactivate);
            return Result.Success();
        }
    }
}