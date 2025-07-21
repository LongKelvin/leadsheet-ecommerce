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

        // If no user ID header, check if this is a direct call (for development)
        if (string.IsNullOrEmpty(userId))
        {
            // For development/testing, allow direct calls without authentication
            if (Context.Request.Headers.ContainsKey("Authorization"))
            {
                Logger.LogWarning("Direct call to FileStorageService detected. In production, all calls should go through API Gateway.");
                // Create a minimal identity for development
                var devClaims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, "dev-user"),
                    new Claim(ClaimTypes.Name, "Development User"),
                    new Claim(ClaimTypes.Email, "dev@example.com")
                };

                var devIdentity = new ClaimsIdentity(devClaims, Scheme.Name);
                var devPrincipal = new ClaimsPrincipal(devIdentity);
                var devTicket = new AuthenticationTicket(devPrincipal, Scheme.Name);

                Logger.LogInformation("Development authentication successful");
                return Task.FromResult(AuthenticateResult.Success(devTicket));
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
