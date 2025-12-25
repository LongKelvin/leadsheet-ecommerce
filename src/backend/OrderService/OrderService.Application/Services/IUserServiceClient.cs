namespace OrderService.Application.Services;

/// <summary>
/// Client for fetching user information from UserService.
/// </summary>
public interface IUserServiceClient
{
    Task<UserInfo?> GetUserInfoAsync(Guid userId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Creates a guest user for anonymous purchases.
    /// Returns existing guest user if email already exists.
    /// </summary>
    Task<GuestUserInfo> CreateGuestUserAsync(string email, string? fullName, CancellationToken cancellationToken = default);
}

/// <summary>
/// User information DTO.
/// </summary>
public sealed class UserInfo
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
}

/// <summary>
/// Guest user information DTO.
/// </summary>
public sealed class GuestUserInfo
{
    public Guid GuestUserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public bool IsGuestAccount { get; init; } = true;
    public DateTime CreatedAt { get; init; }
}
