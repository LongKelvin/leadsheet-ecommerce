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
}
