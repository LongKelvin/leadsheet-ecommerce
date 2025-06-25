// Ignore Spelling: Dto

namespace UserService.Application.Features.Users.DTOs
{
    /// <summary>
    /// Data Transfer Object for user preferences.
    /// </summary>
    public class UserPreferenceDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
