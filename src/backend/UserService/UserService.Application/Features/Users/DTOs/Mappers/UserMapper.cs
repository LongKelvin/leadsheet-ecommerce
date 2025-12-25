// Ignore Spelling: Dto

using UserService.Domain.Entities;
using UserService.Application.Services;

namespace UserService.Application.Features.Users.DTOs.Mappers
{
    /// <summary>
    /// Provides static methods for mapping between ApplicationUser entities and User DTOs.
    /// </summary>
    public static class UserMapper
    {
        /// <summary>
        /// Maps an ApplicationUser entity to a UserDto.
        /// </summary>
        /// <param name="user">The ApplicationUser entity to map.</param>
        /// <param name="roles">Optional: A list of role names associated with the user.</param>
        /// <returns>A new UserDto instance.</returns>
        public static UserDto? ToUserDto(this ApplicationUser user, List<string>? roles = null)
        {
            if (user == null)
                return null;

            return new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName!,
                FirstName = user.FirstName!,
                LastName = user.LastName!,
                FullName = user.GetFullName(),
                UserType = user.UserType,
                Status = user.Status,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt,
                Roles = roles ?? []
            };
        }

        /// <summary>
        /// Maps an ApplicationUser entity to a UserProfileDto, including nested mappings.
        /// </summary>
        /// <param name="user">The ApplicationUser entity to map.</param>
        /// <param name="fileUrlResolver">Service to resolve file IDs to URLs.</param>
        /// <param name="roles">Optional: A list of role names associated with the user.</param>
        /// <returns>A new UserProfileDto instance.</returns>
        public static async Task<UserProfileDto?> ToUserProfileDtoAsync(this ApplicationUser user, IFileUrlResolver fileUrlResolver, List<string>? roles = null)
        {
            if (user == null)
                return null;

            // Resolve profile picture URL from file ID if available
            string? profilePictureUrl = null;
            string? profilePictureObjectKey = null;
#pragma warning disable CS0618 // Type or member is obsolete
            if (user.Profile?.ProfilePictureFileId.HasValue == true)
            {
                profilePictureUrl = await fileUrlResolver.ResolveFileUrlAsync(user.Profile.ProfilePictureFileId.Value);
                // We don't have the object key if only FileId is stored - this needs to be enhanced in the future
            }
            else if (!string.IsNullOrEmpty(user.Profile?.ProfilePictureUrl))
            {
                // Store the object key from the database
                profilePictureObjectKey = user.Profile.ProfilePictureUrl;
                // Resolve it to a full URL for display
                profilePictureUrl = await fileUrlResolver.ResolveObjectKeyToUrlAsync(user.Profile.ProfilePictureUrl);
            }
#pragma warning restore CS0618 // Type or member is obsolete

            var profileDto = new UserProfileDto
            {
                // Properties from ApplicationUser
                UserId = user.Id,
                UserName = user.UserName!,
                FirstName = user.FirstName ?? string.Empty,
                LastName = user.LastName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber, // From IdentityUser<Guid>
                UserType = user.UserType, // From ApplicationUser
                IsActive = user.IsActive, // From ApplicationUser

                // Properties from UserProfile
                Id = user.Profile?.Id ?? Guid.Empty,
                Bio = user.Profile?.Bio,
                ProfilePictureUrl = profilePictureUrl,
                ProfilePictureObjectKey = profilePictureObjectKey,
                CompanyName = user.Profile?.CompanyName,
                DateOfBirth = user.Profile?.DateOfBirth,
                MusicalGenres = user.Profile?.MusicalGenres,
                Instruments = user.Profile?.Instruments,
                Website = user.Profile?.Website,
                CreatedAt = user.Profile?.CreatedAt ?? user.CreatedAt,
                UpdatedAt = user.Profile?.UpdatedAt ?? DateTime.MinValue,

                // Roles are passed in
                Roles = roles ?? []
            };

            // Map nested collections
            if (user.Preferences != null)
            {
                // Ensure UserPreferenceMapper and UserAddressMapper exist and have ToDto methods
                profileDto.Preferences = [.. user.Preferences.Select(p => UserPreferenceMapper.ToDto(p)!)];
            }

            if (user.Addresses != null)
            {
                profileDto.Addresses = [.. user.Addresses.Select(a => UserAddressMapper.ToDto(a)!)];
            }

            return profileDto;
        }
    }
}