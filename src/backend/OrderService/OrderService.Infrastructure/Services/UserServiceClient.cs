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

    public async Task<GuestUserInfo> CreateGuestUserAsync(string email, string? fullName, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creating guest user for email {Email}", email);

            var request = new CreateGuestUserRequest
            {
                Email = email,
                FullName = fullName
            };

            var response = await _httpClient.PostAsJsonAsync("/api/users/guest", request, cancellationToken);

            // Handle 409 Conflict - user account already exists
            if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning(
                    "Full account already exists for email {Email}. Response: {ErrorContent}",
                    email, errorContent);
                
                throw new InvalidOperationException(
                    $"An account already exists with email '{email}'. Please sign in to continue with your purchase.");
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "UserService returned {StatusCode} when creating guest user for {Email}: {ErrorContent}",
                    response.StatusCode, email, errorContent);
                throw new InvalidOperationException(
                    $"Failed to create guest user. UserService returned {response.StatusCode}: {errorContent}");
            }

            var guestUser = await response.Content.ReadFromJsonAsync<GuestUserDto>(cancellationToken)
                ?? throw new InvalidOperationException("Failed to deserialize guest user response");

            _logger.LogInformation("Guest user created: {UserId} for email {Email}", guestUser.GuestUserId, email);

            return new GuestUserInfo
            {
                GuestUserId = guestUser.GuestUserId,
                Email = guestUser.Email,
                FullName = guestUser.FullName,
                IsGuestAccount = guestUser.IsGuestAccount,
                CreatedAt = guestUser.CreatedAt
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error creating guest user for email {Email}", email);
            throw new InvalidOperationException($"Failed to create guest user: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating guest user for email {Email}", email);
            throw;
        }
    }

    private sealed class UserDto
    {
        public Guid Id { get; init; }
        public string Email { get; init; } = string.Empty;
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
    }

    private sealed class CreateGuestUserRequest
    {
        public string Email { get; set; } = string.Empty;
        public string? FullName { get; set; }
    }

    private sealed class GuestUserDto
    {
        public Guid GuestUserId { get; init; }
        public string Email { get; init; } = string.Empty;
        public string FullName { get; init; } = string.Empty;
        public bool IsGuestAccount { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
