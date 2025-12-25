namespace Shared.Common.DTOs;

/// <summary>
/// Request to create a guest user for anonymous purchases.
/// </summary>
public sealed class CreateGuestUserRequest
{
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
}
