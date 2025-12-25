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
#pragma warning disable CS0618 // Type or member is obsolete
            profile.ProfilePictureUrl = !string.IsNullOrWhiteSpace(request.ProfilePictureObjectKey) 
                ? request.ProfilePictureObjectKey 
                : request.ProfilePictureUrl ?? string.Empty;
#pragma warning restore CS0618 // Type or member is obsolete
            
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
#pragma warning disable CS0618 // Type or member is obsolete
                ProfilePictureUrl = !string.IsNullOrWhiteSpace(request.ProfilePictureObjectKey) 
                    ? request.ProfilePictureObjectKey 
                    : request.ProfilePictureUrl ?? string.Empty,
#pragma warning restore CS0618 // Type or member is obsolete
                Bio = request.Bio,
                MusicalGenres = request.MusicalGenres,
                Instruments = request.Instruments,
                Website = request.Website,
                CompanyName = request.CompanyName
            };
        }
    }
}