using System.ComponentModel.DataAnnotations;

namespace UserService.Infrastructure.Configuration;

/// <summary>
/// OpenIddict client configuration options.
/// </summary>
public sealed class OpenIddictOptions
{
    public const string SectionName = "OpenIddict";

    [Required]
    public string ClientId { get; init; } = default!;

    [Required(ErrorMessage = "OpenIddict:ClientSecret is required")]
    public string ClientSecret { get; init; } = default!;

    public string DisplayName { get; init; } = "Lead Sheet Client";

    [Required]
    public string RedirectUri { get; init; } = default!;

    /// <summary>
    /// The issuer URI for OpenIddict tokens. When behind a reverse proxy (e.g., API Gateway),
    /// this should be set to the public-facing URL of the gateway.
    /// </summary>
    public string? Issuer { get; init; }
}
