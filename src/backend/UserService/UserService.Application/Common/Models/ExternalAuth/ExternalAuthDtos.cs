using UserService.Application.Common.Models.Token;

namespace UserService.Application.Common.Models.ExternalAuth;

public class AuthorizeResult
{
    public bool IsSuccess { get; set; }
    public Microsoft.AspNetCore.Authentication.AuthenticationProperties? AuthenticationProperties { get; set; }
    public string? AuthenticationScheme { get; set; }
    public TokenErrorResponse? Error { get; set; }
}

public class CallbackResult
{
    public bool IsSuccess { get; set; }
    public string? RedirectUrl { get; set; }
    public TokenErrorResponse? Error { get; set; }
}

public class TokenExchangeResult
{
    public bool IsSuccess { get; set; }
    public System.Security.Claims.ClaimsPrincipal? Principal { get; set; }
    public TokenErrorResponse? Error { get; set; }
}

public class AuthorizationCodeData
{
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public string? Name { get; set; }
    public List<string>? Scopes { get; set; }
}

public class OriginalRequestData
{
    public string? ClientId { get; set; }
    public string? RedirectUri { get; set; }
    public string? ResponseType { get; set; }
    public string? Scope { get; set; }
    public string? State { get; set; }
    public string? CodeChallenge { get; set; }
    public string? CodeChallengeMethod { get; set; }
    public string? Nonce { get; set; }
    public string? ResponseMode { get; set; }
    public string[] Scopes { get; set; } = [];
    public Dictionary<string, string> Parameters { get; set; } = [];
}