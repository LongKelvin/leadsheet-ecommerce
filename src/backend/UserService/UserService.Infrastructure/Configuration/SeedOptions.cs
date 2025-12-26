using System.ComponentModel.DataAnnotations;

namespace UserService.Infrastructure.Configuration;

/// <summary>
/// Database seed configuration options.
/// </summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    [Required(ErrorMessage = "Seed:AdminEmail is required")]
    [EmailAddress]
    public string AdminEmail { get; init; } = default!;

    [Required(ErrorMessage = "Seed:AdminPassword is required")]
    [MinLength(6)]
    public string AdminPassword { get; init; } = default!;

    [Required(ErrorMessage = "Seed:TestEmail is required")]
    [EmailAddress]
    public string TestEmail { get; init; } = default!;

    [Required(ErrorMessage = "Seed:TestPassword is required")]
    [MinLength(6)]
    public string TestPassword { get; init; } = default!;
}
