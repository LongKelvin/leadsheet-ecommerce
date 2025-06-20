// Ignore Spelling: Dto Bio

namespace UserService.Application.Features.Users.DTOs
{
    /// <summary>
    /// Data Transfer Object for extended user profile information.
    /// </summary>
    public class UserProfileDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string? Bio { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string? CompanyName { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? MusicalGenres { get; set; }
        public string? Instruments { get; set; }
        public string? Website { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public List<UserPreferenceDto> Preferences { get; set; } = new List<UserPreferenceDto>();
        public List<UserAddressDto> Addresses { get; set; } = new List<UserAddressDto>();
        public List<string> Roles { get; set; } = new List<string>(); // Role names
    }
}
