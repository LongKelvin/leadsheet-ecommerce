using MediatR;

using Microsoft.Extensions.Logging;

using UserService.Application.Common.Models;
using UserService.Application.Features.Users.Commands;
using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Features.Users.Handlers
{
    public class UpdateUserProfileCommandHandler(
        IUserRepository userRepository,
        ILogger<UpdateUserProfileCommandHandler> logger) : IRequestHandler<UpdateUserProfileCommand, Result>
    {
        private readonly IUserRepository _userRepository = userRepository;
        private readonly ILogger<UpdateUserProfileCommandHandler> _logger = logger;

        public async Task<Result> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetUserByIdAsync(request.UserId,
        u => u.Profile!,
    u => u.UserRoles,
    u => u.Preferences,
    u => u.Addresses);

            if (user == null)
            {
                _logger.LogWarning("Attempt to update profile for non-existent user ID: {UserId}", request.UserId);
                return Result.Failure("User not found.", "USER_NOT_FOUND");
            }

            user.FirstName = request.FirstName;
            user.LastName = request.LastName;
            user.PhoneNumber = request.PhoneNumber;

            if (request.DateOfBirth is not null)
            {
                user.Profile!.DateOfBirth = request.DateOfBirth;
            }

            user.Profile ??= new UserProfile();

            user.Profile!.ProfilePictureUrl = request.ProfilePictureUrl ?? string.Empty;
            user.Profile.Bio = request.Bio;

            try
            {
                _userRepository.Update(user);
                await _userRepository.SaveChangesAsync();
                _logger.LogInformation("User profile updated successfully for {UserId}", request.UserId);
                return Result.Success();
            }
            catch (Exception ex)
            {
                var errors = ex.Message;
                _logger.LogError(ex, "User profile update failed for {UserId}: {Errors}", request.UserId, errors);
                return Result.Failure(errors, "USER_PROFILE_UPDATE_FAILED");
            }
        }
    }
}