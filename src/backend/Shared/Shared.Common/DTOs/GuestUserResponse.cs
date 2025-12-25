namespace Shared.Common.DTOs;

/// <summary>
/// Response containing guest user details.
/// Used for cross-service communication when creating guest users.
/// </summary>
public sealed class GuestUserResponse
{
    public Guid GuestUserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public bool IsGuestAccount { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}
