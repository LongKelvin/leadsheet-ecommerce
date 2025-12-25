namespace FileStorageService.Api.Services;

/// <summary>
/// Service for extracting user context from gateway headers or development fallback
/// </summary>
public interface IUserContextService
{
    /// <summary>
    /// Gets the current user's ID from gateway headers (X-User-Id) or development fallback
    /// </summary>
    /// <returns>User ID as Guid</returns>
    /// <exception cref="UnauthorizedAccessException">When user ID cannot be found or is invalid</exception>
    Guid GetUserId();

    /// <summary>
    /// Gets the current user's email from gateway headers (X-User-Email) or development fallback
    /// </summary>
    /// <returns>User email address</returns>
    /// <exception cref="UnauthorizedAccessException">When user email cannot be found</exception>
    string GetUserEmail();

    /// <summary>
    /// Gets the current user's roles from gateway headers (X-User-Roles) or development fallback
    /// </summary>
    /// <returns>Array of user roles</returns>
    string[] GetUserRoles();

    /// <summary>
    /// Checks if the current user is authenticated
    /// </summary>
    /// <returns>True if authenticated, false otherwise</returns>
    bool IsAuthenticated();
}
