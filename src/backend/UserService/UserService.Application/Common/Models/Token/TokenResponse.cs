namespace UserService.Application.Common.Models.Token
{
    public class TokenResponse
    {
        public string AccessToken { get; set; } = default!;
        public string TokenType { get; set; } = "Bearer";
        public int ExpiresIn { get; set; }
        public string Scope { get; set; } = default!;
    }

}
