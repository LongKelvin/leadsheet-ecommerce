using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using OrderService.Application.Services;

namespace OrderService.Infrastructure.Services;

/// <summary>
/// HTTP client for UserService integration.
/// </summary>
public sealed class UserServiceClient : IUserServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<UserServiceClient> _logger;

    public UserServiceClient(HttpClient httpClient, ILogger<UserServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<UserInfo?> GetUserInfoAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Fetching user info for {UserId}", userId);

            var response = await _httpClient.GetAsync($"/api/users/{userId}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Failed to fetch user {UserId}: {StatusCode}",
                    userId, response.StatusCode);
                return null;
            }

            var user = await response.Content.ReadFromJsonAsync<UserDto>(cancellationToken);

            if (user == null)
            {
                return null;
            }

            return new UserInfo
            {
                Id = user.Id,
                Email = user.Email,
                FullName = $"{user.FirstName} {user.LastName}".Trim()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching user info for {UserId}", userId);
            return null;
        }
    }

    private sealed class UserDto
    {
        public Guid Id { get; init; }
        public string Email { get; init; } = string.Empty;
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
    }
}
