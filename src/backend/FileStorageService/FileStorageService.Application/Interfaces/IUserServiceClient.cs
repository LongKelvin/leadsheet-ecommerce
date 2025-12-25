namespace FileStorageService.Application.Interfaces;

/// <summary>
/// Interface for UserService API client (via API Gateway).
/// </summary>
public interface IUserServiceClient
{
    Task<bool> ValidateUserAsync(string userId, string jwtToken);

    // ... other user-related methods
}