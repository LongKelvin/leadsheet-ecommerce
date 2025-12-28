using System.ComponentModel.DataAnnotations;

namespace LeadService.Infrastructure.Configuration;

/// <summary>
/// Database connection string options
/// </summary>
public class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    [Required(ErrorMessage = "ConnectionStrings:UserDbContext is required")]
    public string UserDbContext { get; init; } = default!;
}
