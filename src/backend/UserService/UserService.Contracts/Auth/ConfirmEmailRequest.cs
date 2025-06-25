// Ignore Spelling: Auth

namespace UserService.Contracts.Auth
{
    public record ConfirmEmailRequest(string UserId, string Token);
}
