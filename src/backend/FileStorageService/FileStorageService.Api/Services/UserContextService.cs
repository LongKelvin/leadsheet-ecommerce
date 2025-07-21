// Ignore Spelling: Accessor

namespace FileStorageService.Api.Services;

/// <summary>
/// Implementation of user context service that reads from gateway headers
/// </summary>
public class UserContextService : IUserContextService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IConfiguration _configuration;
    private readonly ILogger<UserContextService> _logger;

    public UserContextService(
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration,
        ILogger<UserContextService> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _configuration = configuration;
        _logger = logger;
    }

    public Guid GetUserId()
    {
        var httpContext = _httpContextAccessor.HttpContext ?? throw new UnauthorizedAccessException("No HTTP context available");

        // Try to get user ID from gateway header first
        if (httpContext.Request.Headers.TryGetValue("X-User-Id", out var userIdHeader))
        {
            if (Guid.TryParse(userIdHeader.ToString(), out var userId))
            {
                _logger.LogDebug("Retrieved user ID from gateway header: {UserId}", userId);
                return userId;
            }
            _logger.LogWarning("Invalid user ID format in gateway header: {UserIdHeader}", userIdHeader!);
        }

        // Development fallback - use a test user ID when not going through gateway
        var environment = _configuration.GetValue<string>("ASPNETCORE_ENVIRONMENT") ?? "Production";
        if (environment.Equals("Development", StringComparison.OrdinalIgnoreCase))
        {
            var devUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            _logger.LogInformation("Using development fallback user ID for direct testing: {DevUserId}", devUserId);
            return devUserId;
        }

        _logger.LogError("No user ID found in gateway headers and not in development mode");
        throw new UnauthorizedAccessException("User ID not found in request headers");
    }

    public string GetUserEmail()
    {
        var httpContext = _httpContextAccessor.HttpContext ?? throw new UnauthorizedAccessException("No HTTP context available");

        // Try to get user email from gateway header first
        if (httpContext.Request.Headers.TryGetValue("X-User-Email", out var emailHeader))
        {
            var email = emailHeader.ToString();
            if (!string.IsNullOrWhiteSpace(email))
            {
                _logger.LogDebug("Retrieved user email from gateway header: {Email}", email);
                return email;
            }
        }

        // Development fallback
        var environment = _configuration.GetValue<string>("ASPNETCORE_ENVIRONMENT") ?? "Production";
        if (environment.Equals("Development", StringComparison.OrdinalIgnoreCase))
        {
            const string devEmail = "dev-user@example.com";
            _logger.LogInformation("Using development fallback email for direct testing: {DevEmail}", devEmail);
            return devEmail;
        }

        _logger.LogError("No user email found in gateway headers and not in development mode");
        throw new UnauthorizedAccessException("User email not found in request headers");
    }

    public string[] GetUserRoles()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            return [];
        }

        // Try to get user roles from gateway header first
        if (httpContext.Request.Headers.TryGetValue("X-User-Roles", out var rolesHeader))
        {
            var rolesString = rolesHeader.ToString();
            if (!string.IsNullOrWhiteSpace(rolesString))
            {
                var roles = rolesString.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                     .Select(r => r.Trim())
                                     .ToArray();
                _logger.LogDebug("Retrieved user roles from gateway header: {Roles}", string.Join(", ", roles));
                return roles;
            }
        }

        // Development fallback
        var environment = _configuration.GetValue<string>("ASPNETCORE_ENVIRONMENT") ?? "Production";
        if (environment.Equals("Development", StringComparison.OrdinalIgnoreCase))
        {
            var devRoles = new[] { "User", "Developer" };
            _logger.LogInformation("Using development fallback roles for direct testing: {DevRoles}", string.Join(", ", devRoles));
            return devRoles;
        }

        _logger.LogDebug("No user roles found in gateway headers");
        return [];
    }

    public bool IsAuthenticated()
    {
        try
        {
            var userId = GetUserId();
            return userId != Guid.Empty;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}