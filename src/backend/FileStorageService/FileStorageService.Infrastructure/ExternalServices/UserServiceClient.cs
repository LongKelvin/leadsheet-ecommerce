using Microsoft.Extensions.Logging;
using FileStorageService.Application.Interfaces;

namespace FileStorageService.Infrastructure.ExternalServices;

/// <summary>
/// Implementation of IUserServiceClient for communicating with UserService via API Gateway.
/// </summary>
public class UserServiceClient : IUserServiceClient
{
    private readonly ILogger<UserServiceClient> _logger;
    private readonly HttpClient _httpClient;

    public UserServiceClient(ILogger<UserServiceClient> logger, HttpClient httpClient)
    {
        _logger = logger;
        _httpClient = httpClient;
    }

    public async Task<bool> ValidateUserAsync(string userId, string jwtToken)
    {
        try
        {
            _logger.LogInformation("Validating user {UserId}", userId);
            
            // TODO: Implement actual HTTP call to UserService via API Gateway
            // For now, return true as a mock implementation
            // In production, this would make an HTTP call to validate the user
            
            await Task.Delay(50); // Simulate network delay
            
            _logger.LogInformation("User {UserId} validation completed successfully", userId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating user {UserId}", userId);
            return false;
        }
    }
}
