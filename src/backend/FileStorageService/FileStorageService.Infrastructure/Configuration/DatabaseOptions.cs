using System.ComponentModel.DataAnnotations;

namespace FileStorageService.Infrastructure.Configuration;

/// <summary>
/// Database connection options
/// </summary>
public class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required(ErrorMessage = "Database:ConnectionString is required")]
    public string ConnectionString { get; init; } = default!;
}
