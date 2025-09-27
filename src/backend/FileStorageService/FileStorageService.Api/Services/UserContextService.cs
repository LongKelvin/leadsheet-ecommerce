// Ignore Spelling: Accessor

namespace FileStorageService.Api.Services;

/// <summary>
/// Implementation of user context service that reads from gateway headers
/// </summary>
public class UserContextService(
    IHttpContextAccessor httpContextAccessor,

    ILogger<UserContextService> logger) : IUserContextService
{
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
    private readonly ILogger<UserContextService> _logger = logger;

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