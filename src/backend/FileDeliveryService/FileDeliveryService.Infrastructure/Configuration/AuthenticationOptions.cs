using System.ComponentModel.DataAnnotations;

namespace FileDeliveryService.Infrastructure.Configuration;

/// <summary>
/// Authentication configuration options.
/// Binds to "Authentication" section in configuration.
/// </summary>
public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    /// <summary>
    /// OIDC Authority URL for JWT validation.
    /// </summary>
    [Required(ErrorMessage = "Authentication Authority is required")]
    public string Authority { get; set; } = string.Empty;
}
