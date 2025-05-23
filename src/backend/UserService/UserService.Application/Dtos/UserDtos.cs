// Ignore Spelling: Dtos

using System.ComponentModel.DataAnnotations;

namespace UserService.Application.Dtos
{

    public record RegisterRequest(
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required, StringLength(100, MinimumLength = 8)] string Password,
        [StringLength(256)] string? DisplayName,
        [StringLength(100)] string? FirstName,
        [StringLength(100)] string? LastName
    );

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
