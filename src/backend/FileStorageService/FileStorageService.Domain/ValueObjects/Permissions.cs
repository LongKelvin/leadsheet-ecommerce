namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Defines access permissions for a file.
/// </summary>
public sealed record Permissions
{
    public Guid UserId { get; }
    public string Role { get; }
    public string[] Rights { get; }
    public Permissions(Guid userId, string role, params string[] rights)
    {
        UserId = userId;
        Role = role;
        Rights = rights;
    }
}
