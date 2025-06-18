// Ignore Spelling: Auth

using System.ComponentModel.DataAnnotations;

namespace UserService.Contracts.Auth
{
    public record RegisterRequest(
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required, StringLength(100, MinimumLength = 8)] string Password,
        [Required, StringLength(100, MinimumLength = 8)] string ConfirmPassword,
        [Required] string UserName,
        string? DisplayName,
        [StringLength(100)] string? FirstName,
        [StringLength(100)] string? LastName
    );
}