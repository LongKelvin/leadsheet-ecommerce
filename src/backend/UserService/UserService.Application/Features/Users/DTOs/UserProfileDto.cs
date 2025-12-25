// Ignore Spelling: Dto Bio

using UserService.Domain.Enums;

namespace UserService.Application.Features.Users.DTOs
{
    /// <summary>
    /// Data Transfer Object for extended user profile information.
    /// </summary>
    public class UserProfileDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public UserType UserType { get; set; }
        public string? Bio { get; set; }
        public string? ProfilePictureUrl { get; set; }
        /// <summary>
        /// The object key used to store the profile picture in FileStorageService.
        /// This is what gets saved to the database and should be used for updates.
        /// </summary>
        public string? ProfilePictureObjectKey { get; set; }
        public string? CompanyName { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? MusicalGenres { get; set; }
        public string? Instruments { get; set; }
        public string? Website { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public bool IsActive { get; set; }

        public List<UserPreferenceDto> Preferences { get; set; } = [];
        public List<UserAddressDto> Addresses { get; set; } = [];
        public List<string> Roles { get; set; } = []; // Role names
    }
}