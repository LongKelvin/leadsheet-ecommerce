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
                Email = user.Email ?? string.Empty, // Handle null ability
                UserName = user.UserName!,
                FirstName = user.FirstName!,
                LastName = user.LastName!,
                FullName = user.GetFullName(), // Leverage domain method
                UserType = user.UserType,
                Status = user.Status,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt,
                Roles = roles ?? [] // Populate roles if provided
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
                Id = user.Profile?.Id ?? Guid.Empty, // Assuming profile ID or empty if no profile
                UserId = user.Id,
                Bio = user.Profile?.Bio,
                ProfilePictureUrl = user.Profile?.ProfilePictureUrl,
                CompanyName = user.Profile?.CompanyName,
                DateOfBirth = user.Profile?.DateOfBirth,
                MusicalGenres = user.Profile?.MusicalGenres,
                Instruments = user.Profile?.Instruments,
                Website = user.Profile?.Website,
                CreatedAt = user.Profile?.CreatedAt ?? default, // Default if profile is null
                UpdatedAt = user.Profile?.UpdatedAt ?? default, // Default if profile is null
                Roles = roles ?? []
            };

            // Map nested collections
            if (user.Preferences != null)
            {
                profileDto.Preferences = user.Preferences.Select(p => UserPreferenceMapper.ToDto(p)).ToList()!;
            }
            if (user.Addresses != null)
            {
                profileDto.Addresses = user.Addresses.Select(a => UserAddressMapper.ToDto(a)).ToList()!;
            }

            return profileDto;
        }
    }
}