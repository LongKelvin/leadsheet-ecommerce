using UserService.Application.Features.Users.Commands;
using UserService.Domain.Entities;

namespace UserService.Application.Features.Users.DTOs.Mappers
{
    public static class UserProfileMapper
    {
        public static void MapBasicProfileUpdate(this ApplicationUser user, UpdateUserProfileCommand request)
        {
            user.FirstName = request.FirstName;
            user.LastName = request.LastName;
            user.PhoneNumber = request.PhoneNumber;
        }

        public static void MapProfileUpdate(this UserProfile profile, UpdateUserProfileCommand request)
        {
            if (request.DateOfBirth is not null)
                profile.DateOfBirth = request.DateOfBirth;

            // Use ProfilePictureObjectKey if available, otherwise fall back to ProfilePictureUrl
            // This ensures we store object keys in the database, not resolved URLs
            profile.ProfilePictureUrl = !string.IsNullOrWhiteSpace(request.ProfilePictureObjectKey) 
                ? request.ProfilePictureObjectKey 
                : request.ProfilePictureUrl ?? string.Empty;
            
            profile.Bio = request.Bio;
            profile.UpdatedAt = DateTime.UtcNow;
            profile.MusicalGenres = request.MusicalGenres;
            profile.Instruments = request.Instruments;
            profile.Website = request.Website;
            profile.CompanyName = request.CompanyName;
        }

        public static UserProfile ToNewUserProfile(this UpdateUserProfileCommand request, Guid userId)
        {
            return new UserProfile
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                DateOfBirth = request.DateOfBirth,
                // Use ProfilePictureObjectKey if available, otherwise fall back to ProfilePictureUrl
                ProfilePictureUrl = !string.IsNullOrWhiteSpace(request.ProfilePictureObjectKey) 
                    ? request.ProfilePictureObjectKey 
                    : request.ProfilePictureUrl ?? string.Empty,
                Bio = request.Bio,
                MusicalGenres = request.MusicalGenres,
                Instruments = request.Instruments,
                Website = request.Website,
                CompanyName = request.CompanyName
            };
        }
    }
}