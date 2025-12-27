using System.ComponentModel.DataAnnotations;

namespace OrderService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for JWT authentication.
/// </summary>
public class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    /// <summary>
    /// OIDC Authority URL (UserService).
    /// </summary>
    [Required(ErrorMessage = "Authentication:Authority is required")]
    [Url(ErrorMessage = "Authentication:Authority must be a valid URL")]
    public string Authority { get; init; } = default!;
}
