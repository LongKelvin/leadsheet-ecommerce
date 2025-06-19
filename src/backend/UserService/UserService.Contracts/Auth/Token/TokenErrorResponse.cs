// Ignore Spelling: Auth

namespace UserService.Contracts.Auth.Token
{
    public class TokenErrorResponse
    {
        public string Error { get; set; } = string.Empty;
        public string? ErrorDescription { get; set; }
    }

}
