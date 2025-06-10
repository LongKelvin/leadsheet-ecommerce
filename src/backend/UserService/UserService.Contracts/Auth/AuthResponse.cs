// Ignore Spelling: Auth

namespace UserService.Contracts.Auth
{
    public record AuthResponse(string AccessToken, DateTime ExpiresAt);
}