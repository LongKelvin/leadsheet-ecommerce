using MediatR;

using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.Commands;
using UserService.Application.Features.Users.DTOs.Mappers;
using UserService.Domain.Interfaces;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Features.Users.Handlers
{
    public class UpdateUserProfileCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ILogger<UpdateUserProfileCommandHandler> logger)
        : IRequestHandler<UpdateUserProfileCommand, Result>
    {
        private readonly IUserRepository _userRepository = userRepository;
        private readonly IUnitOfWork _unitOfWork = unitOfWork;
        private readonly ILogger<UpdateUserProfileCommandHandler> _logger = logger;

        public async Task<Result> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
        {
            // Get user (with navigation includes if needed)
            var user = await _userRepository.GetUserByIdAsync(
                request.UserId,
                u => u.Profile!,
                u => u.UserRoles,
                u => u.Preferences,
                u => u.Addresses
            );

            if (user is null)
            {
                _logger.LogWarning("Attempt to update profile for non-existent user ID: {UserId}", request.UserId);
                return Result.Failure("User not found.", "USER_NOT_FOUND");
            }

            // Map basic user fields
            user.MapBasicProfileUpdate(request);

            // If user has no profile, create a new one
            if (user.Profile is null)
            {
                var newProfile = request.ToNewUserProfile(user.Id);
                user.Profile = newProfile;
                await _unitOfWork.UserProfiles.AddAsync(newProfile);
            }
            else
            {
                user.Profile.MapProfileUpdate(request);
            }

            try
            {
                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("User profile updated successfully for {UserId}", request.UserId);
                return Result.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "User profile update failed for {UserId}: {ErrorMessage}", request.UserId, ex.Message);
                return Result.Failure("An error occurred while updating the profile.", "USER_PROFILE_UPDATE_FAILED");
            }
        }
    }
}