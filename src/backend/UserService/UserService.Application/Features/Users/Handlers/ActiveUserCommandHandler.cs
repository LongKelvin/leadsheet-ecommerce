using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.Commands;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Users.Handlers
{
    public class ActiveUserCommandHandler(
        UserManager<ApplicationUser> _userManager,
        ILogger<ActiveUserCommandHandler> _logger) : IRequestHandler<ActivateUserCommand, Result>
    {
        public async Task<Result> Handle(ActivateUserCommand request, CancellationToken cancellationToken)
        {
            var userToActive = await _userManager.FindByIdAsync(request.UserIdToActivate.ToString());

            if (userToActive == null)
            {
                _logger.LogWarning("User not found with ID: {UserId}", request.UserIdToActivate);
                return Result.Failure("User not found.", "USER_NOT_FOUND");
            }

            // Active user

            if (!userToActive.IsActive())
                userToActive.Activate();

            var result = await _userManager.UpdateAsync(userToActive);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogWarning("User active failed for {UserId}: {Errors}", request.UserIdToActivate, errors);
                return Result.Failure(errors, "USER_ACTIVE_FAILED");
            }

            _logger.LogInformation("User active successfully for {UserId}", request.UserIdToActivate);
            return Result.Success();
        }
    }
}