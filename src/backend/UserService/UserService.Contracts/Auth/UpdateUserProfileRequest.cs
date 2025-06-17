namespace UserService.Contracts.Auth
{
    public record UpdateUserProfileRequest(string Email, string Username, string DisplayName, string? PhoneNumber);
}