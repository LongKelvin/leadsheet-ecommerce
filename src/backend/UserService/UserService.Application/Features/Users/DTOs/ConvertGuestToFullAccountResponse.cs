namespace UserService.Application.Features.Users.DTOs;

/// <summary>
/// Response for guest account conversion.
/// </summary>
public sealed class ConvertGuestToFullAccountResponse
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public bool IsGuestAccount { get; set; }
    public DateTime ConvertedAt { get; set; }
}
