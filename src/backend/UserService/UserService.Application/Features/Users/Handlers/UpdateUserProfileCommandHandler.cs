using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.Commands;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Users.Handlers
{
    public class UpdateUserProfileCommandHandler(
        UserManager<ApplicationUser> userManager,
        ILogger<UpdateUserProfileCommandHandler> logger) : IRequestHandler<UpdateUserProfileCommand, Result>
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly ILogger<UpdateUserProfileCommandHandler> _logger = logger;

        public async Task<Result> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
        {
            ApplicationUser? user = await _userManager.FindByIdAsync(request.UserId.ToString());
            if (user == null)
            {
                _logger.LogWarning("Attempt to update profile for non-existent user ID: {UserId}", request.UserId);
                return Result.Failure("User not found.", "USER_NOT_FOUND");
            }

            user.FirstName = request.FirstName;
            user.LastName = request.LastName;
            user.PhoneNumber = request.PhoneNumber;
            user.Profile!.DateOfBirth = request.DateOfBirth;
            user.Profile.ProfilePictureUrl = request.ProfilePictureUrl;
            user.Profile.Bio = request.Bio;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogWarning("User profile update failed for {UserId}: {Errors}", request.UserId, errors);
                return Result.Failure(errors, "USER_PROFILE_UPDATE_FAILED");
            }

            _logger.LogInformation("User profile updated successfully for {UserId}", request.UserId);
            return Result.Success();
        }
    }
}