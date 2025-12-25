// Ignore Spelling: Auth Dto

namespace UserService.Application.Features.Auth.DTOs
{
    public class TokenResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public string TokenType { get; set; } = "Bearer";
        public int ExpiresIn { get; set; }
        public string? RefreshToken { get; set; }
        public string? Scope { get; set; }
        public DateTime RefreshTokenExpiration { get; set; }
    }
}
