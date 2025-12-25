namespace UserService.Application.Features.Users.DTOs;

/// <summary>
/// Response containing guest user details.
/// </summary>
public sealed class CreateGuestUserResponse
{
    public Guid GuestUserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public bool IsGuestAccount { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}
