// Ignore Spelling: Auth

namespace UserService.Contracts.Auth
{
    public class AuthResponse
    {
        public bool Success { get; set; }
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public int? ExpiresIn { get; set; } // in seconds
        public string TokenType { get; set; } = "Bearer";
        public UserProfileResponse? User { get; set; }
        public List<string>? Errors { get; set; }
        public List<string>? Messages { get; set; }

        public static AuthResponse Fail(params string[] errors) =>
            new() { Success = false, Errors = [.. errors] };

        public static AuthResponse Fail(List<string> errors) => new() { Success = false, Errors = errors };


        public static AuthResponse Ok(string msg) => new AuthResponse() { Success = true, Messages = [msg] };
        public static AuthResponse Ok(List<string> msgs) => new() { Success = true, Messages = [.. msgs] };
        public static AuthResponse Ok(string accessToken, string? refreshToken, int expiresIn, UserProfileResponse user) =>
            new()
            {
                Success = true,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiresIn = expiresIn,
                User = user
            };
    }
}