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

        // Try to get user ID from gateway header first (when going through API Gateway)
        if (httpContext.Request.Headers.TryGetValue("X-User-Id", out var userIdHeader))
        {
            if (Guid.TryParse(userIdHeader.ToString(), out var userId))
            {
                _logger.LogDebug("Retrieved user ID from gateway header: {UserId}", userId);
                return userId;
            }
            _logger.LogWarning("Invalid user ID format in gateway header: {UserIdHeader}", userIdHeader!);
        }

        // Fallback: Try to get user ID from JWT claims (direct service calls)
        if (httpContext.User?.Identity?.IsAuthenticated == true)
        {
            var subClaim = httpContext.User.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(subClaim) && Guid.TryParse(subClaim, out var userIdFromClaims))
            {
                _logger.LogDebug("Retrieved user ID from JWT claims: {UserId}", userIdFromClaims);
                return userIdFromClaims;
            }

            // Also try the standard NameIdentifier claim
            var nameIdClaim = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(nameIdClaim) && Guid.TryParse(nameIdClaim, out var userIdFromNameId))
            {
                _logger.LogDebug("Retrieved user ID from NameIdentifier claim: {UserId}", userIdFromNameId);
                return userIdFromNameId;
            }
        }

        throw new UnauthorizedAccessException("User ID not found in request headers or JWT claims");
    }

    public string GetUserEmail()
    {
        var httpContext = _httpContextAccessor.HttpContext ?? throw new UnauthorizedAccessException("No HTTP context available");

        // Try to get user email from gateway header first (when going through API Gateway)
        if (httpContext.Request.Headers.TryGetValue("X-User-Email", out var emailHeader))
        {
            var email = emailHeader.ToString();
            if (!string.IsNullOrWhiteSpace(email))
            {
                _logger.LogDebug("Retrieved user email from gateway header: {Email}", email);
                return email;
            }
        }

        // Fallback: Try to get user email from JWT claims (direct service calls)
        if (httpContext.User?.Identity?.IsAuthenticated == true)
        {
            var emailClaim = httpContext.User.FindFirst("email")?.Value ??
                           httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            if (!string.IsNullOrWhiteSpace(emailClaim))
            {
                _logger.LogDebug("Retrieved user email from JWT claims: {Email}", emailClaim);
                return emailClaim;
            }
        }

        throw new UnauthorizedAccessException("User email not found in request headers or JWT claims");
    }

    public string[] GetUserRoles()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            return [];
        }

        // Try to get user roles from gateway header first (when going through API Gateway)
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

        // Fallback: Try to get user roles from JWT claims (direct service calls)
        if (httpContext.User?.Identity?.IsAuthenticated == true)
        {
            var roleClaims = httpContext.User.FindAll(System.Security.Claims.ClaimTypes.Role)
                                           .Select(c => c.Value)
                                           .ToArray();
            if (roleClaims.Length > 0)
            {
                _logger.LogDebug("Retrieved user roles from JWT claims: {Roles}", string.Join(", ", roleClaims));
                return roleClaims;
            }
        }

        _logger.LogDebug("No user roles found in gateway headers or JWT claims");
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