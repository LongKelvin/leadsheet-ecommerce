namespace UserService.Contracts.Auth
{
    public record UserProfileResponse(string Id, string Username, string Email, string DisplayName, string? PhoneNumber, DateTime? LastLoginAt);
}