// Ignore Spelling: Dto

using UserService.Domain.Entities;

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
        /// <param name="roles">Optional: A list of role names associated with the user.</param>
        /// <returns>A new UserProfileDto instance.</returns>
        public static UserProfileDto? ToUserProfileDto(this ApplicationUser user, List<string>? roles = null)
        {
            if (user == null)
                return null;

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
                ProfilePictureUrl = user.Profile?.ProfilePictureUrl,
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
                profileDto.Preferences = [.. user.Preferences.Select(p => UserPreferenceMapper.ToDto(p))];
            }

            if (user.Addresses != null)
            {
                profileDto.Addresses = [.. user.Addresses.Select(a => UserAddressMapper.ToDto(a))];
            }

            return profileDto;
        }
    }
}