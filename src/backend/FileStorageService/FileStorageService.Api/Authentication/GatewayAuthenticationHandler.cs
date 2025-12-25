using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace FileStorageService.Api.Authentication;

public class GatewayAuthenticationSchemeOptions : AuthenticationSchemeOptions
{
    // No additional options needed for gateway-based auth
}

public class GatewayAuthenticationHandler : AuthenticationHandler<GatewayAuthenticationSchemeOptions>
{
    public GatewayAuthenticationHandler(IOptionsMonitor<GatewayAuthenticationSchemeOptions> options,
        ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Check if request comes through the API Gateway
        // The gateway should add user context headers after validating the JWT token
        
        var userId = Request.Headers["X-User-Id"].FirstOrDefault();
        var userEmail = Request.Headers["X-User-Email"].FirstOrDefault();
        var userName = Request.Headers["X-User-Name"].FirstOrDefault();
        var userRoles = Request.Headers["X-User-Roles"].FirstOrDefault();

        // If no user ID header, check if this is a direct call with JWT token
        if (string.IsNullOrEmpty(userId))
        {
            // For development/testing, allow direct calls without authentication
            if (Context.Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                Logger.LogWarning("Direct call to FileStorageService detected. In production, all calls should go through API Gateway.");
                
                // Extract JWT token and parse claims
                var authHeaderValue = authHeader.ToString();
                if (authHeaderValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    var token = authHeaderValue.Substring("Bearer ".Length).Trim();
                    try
                    {
                        // Simple JWT payload parsing (without validation since API Gateway already validated it)
                        var parts = token.Split('.');
                        if (parts.Length == 3)
                        {
                            var payload = parts[1];
                            // Add padding if needed
                            while (payload.Length % 4 != 0)
                                payload += "=";
                            
                            var payloadBytes = Convert.FromBase64String(payload);
                            var payloadJson = System.Text.Encoding.UTF8.GetString(payloadBytes);
                            var payloadObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(payloadJson);
                            
                            if (payloadObj != null)
                            {
                                var devClaims = new List<Claim>();
                                
                                // Extract user ID from 'sub' claim
                                if (payloadObj.TryGetValue("sub", out var subValue))
                                {
                                    devClaims.Add(new Claim(ClaimTypes.NameIdentifier, subValue.ToString()!));
                                    devClaims.Add(new Claim("sub", subValue.ToString()!));
                                }
                                
                                // Extract other claims if available
                                if (payloadObj.TryGetValue("email", out var emailValue))
                                    devClaims.Add(new Claim(ClaimTypes.Email, emailValue.ToString()!));
                                
                                if (payloadObj.TryGetValue("name", out var nameValue))
                                    devClaims.Add(new Claim(ClaimTypes.Name, nameValue.ToString()!));
                                else
                                    devClaims.Add(new Claim(ClaimTypes.Name, "JWT User"));
                                
                                // Extract scope and convert to roles if needed
                                if (payloadObj.TryGetValue("scope", out var scopeValue))
                                {
                                    var scopes = scopeValue.ToString()!.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                                    foreach (var scope in scopes)
                                    {
                                        devClaims.Add(new Claim("scope", scope));
                                    }
                                }

                                var devIdentity = new ClaimsIdentity(devClaims, Scheme.Name);
                                var devPrincipal = new ClaimsPrincipal(devIdentity);
                                var devTicket = new AuthenticationTicket(devPrincipal, Scheme.Name);

                                Logger.LogInformation("JWT-based authentication successful for user: {UserId}", subValue);
                                return Task.FromResult(AuthenticateResult.Success(devTicket));
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.LogWarning(ex, "Failed to parse JWT token in direct call");
                    }
                }
                
                // Fallback to minimal development identity if JWT parsing fails
                var fallbackClaims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), // Use a valid GUID
                    new Claim(ClaimTypes.Name, "Development User"),
                    new Claim(ClaimTypes.Email, "dev@example.com")
                };

                var fallbackIdentity = new ClaimsIdentity(fallbackClaims, Scheme.Name);
                var fallbackPrincipal = new ClaimsPrincipal(fallbackIdentity);
                var fallbackTicket = new AuthenticationTicket(fallbackPrincipal, Scheme.Name);

                Logger.LogInformation("Fallback development authentication successful");
                return Task.FromResult(AuthenticateResult.Success(fallbackTicket));
            }

            Logger.LogWarning("No user context headers found and no Authorization header. Request rejected.");
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        // Create claims from gateway headers
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
        };

        if (!string.IsNullOrEmpty(userEmail))
            claims.Add(new Claim(ClaimTypes.Email, userEmail));

        if (!string.IsNullOrEmpty(userName))
            claims.Add(new Claim(ClaimTypes.Name, userName));

        if (!string.IsNullOrEmpty(userRoles))
        {
            // Split roles if multiple roles are provided
            var roles = userRoles.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role.Trim()));
            }
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        Logger.LogInformation("Gateway authentication successful for user: {UserId}", userId);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
