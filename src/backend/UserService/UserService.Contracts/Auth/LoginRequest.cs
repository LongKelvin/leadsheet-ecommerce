// Ignore Spelling: Auth

namespace UserService.Contracts.Auth
{
    public record LoginRequest(string EmailOrUserName, string Password);
}