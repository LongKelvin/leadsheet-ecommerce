using Shared.Infrastructure.Constants;

namespace FileStorageService.Api.Services;

/// <summary>
/// HTTP client for communicating with UserService
/// </summary>
public class UserServiceClient(IHttpClientFactory httpClientFactory, ILogger<UserServiceClient> logger)
{
    private readonly HttpClient _httpClient = httpClientFactory.CreateClient(ServiceNames.UserService);
    private readonly ILogger<UserServiceClient> _logger = logger;

    /// <summary>
    /// Gets user information by user ID
    /// </summary>
    /// <param name="userId">User ID</param>
    /// <returns>User information as JSON string</returns>
    public async Task<string?> GetUserInfoAsync(Guid userId)
    {
        try
        {
            _logger.LogInformation("Fetching user info for user ID: {UserId}", userId);

            var response = await _httpClient.GetAsync($"/api/users/{userId}");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Successfully retrieved user info for user ID: {UserId}", userId);
                return content;
            }

            _logger.LogWarning("Failed to get user info for user ID: {UserId}. Status: {StatusCode}",
                userId, response.StatusCode);
            return null;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while fetching user info for user ID: {UserId}", userId);
            return null;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout while fetching user info for user ID: {UserId}", userId);
            return null;
        }
    }

    /// <summary>
    /// Validates if a user exists
    /// </summary>
    /// <param name="userId">User ID to validate</param>
    /// <returns>True if user exists, false otherwise</returns>
    public async Task<bool> ValidateUserExistsAsync(Guid userId)
    {
        try
        {
            _logger.LogInformation("Validating user existence for user ID: {UserId}", userId);

            // Use SendAsync with HEAD method for efficient existence check
            using var request = new HttpRequestMessage(HttpMethod.Head, $"/api/users/{userId}");
            var response = await _httpClient.SendAsync(request);
            var exists = response.IsSuccessStatusCode;

            _logger.LogInformation("User {UserId} exists: {Exists}", userId, exists);
            return exists;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating user existence for user ID: {UserId}", userId);
            return false;
        }
    }
}
