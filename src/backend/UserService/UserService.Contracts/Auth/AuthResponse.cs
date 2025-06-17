// Ignore Spelling: Auth

namespace UserService.Contracts.Auth
{
    public record AuthResponse(bool Success, List<string>? Error = null);
}