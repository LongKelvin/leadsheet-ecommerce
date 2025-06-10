namespace UserService.Contracts.Auth
{
    public record UserResponse(
        Guid Id,
        string Email,
        string? DisplayName,
        string? FirstName,
        string? LastName,
        bool IsEmailVerified,
        DateTime CreatedAt
    );
}
