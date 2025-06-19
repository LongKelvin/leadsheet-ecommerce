// Ignore Spelling: Auth

namespace UserService.Contracts.Auth
{
    public class UserProfileResponse(
        string id,
        string email,
        string userName,
        string displayName,
        string firstName,
        string lastName,
        DateTime? lastLoginAt)
    {
        public string Id { get; set; } = id;
        public string Email { get; set; } = email;
        public string Username { get; set; } = userName;
        public string? DisplayName { get; set; } = displayName;
        public string? FirstName { get; set; } = firstName;
        public string? LastName { get; set; } = lastName;
        public DateTime? LastLoginAt { get; set; } = lastLoginAt;
    }

}