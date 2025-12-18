namespace OrderService.Application.Services;

/// <summary>
/// Client for fetching user information from UserService.
/// </summary>
public interface IUserServiceClient
{
    Task<UserInfo?> GetUserInfoAsync(Guid userId, CancellationToken cancellationToken = default);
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
