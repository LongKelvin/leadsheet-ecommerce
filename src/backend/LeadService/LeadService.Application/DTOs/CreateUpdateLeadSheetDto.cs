using LeadService.Domain.Enums;

namespace LeadService.Application.DTOs;

public class CreateLeadSheetDto
{
    public string Title { get; set; } = string.Empty;
    public string Composer { get; set; } = string.Empty;
    public string? Arranger { get; set; }
    public string? Lyricist { get; set; }
    public Genre Genre { get; set; }
    public Category Category { get; set; } = Category.Jazz; // Default category
    public string KeySignature { get; set; } = string.Empty;
    public int? Tempo { get; set; }
    public string? TimeSignature { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public int? DurationSeconds { get; set; }
    public string? Description { get; set; }
    public string? ChordProgression { get; set; }
    public string? Form { get; set; }
    public decimal Price { get; set; } = 0;
    public string Currency { get; set; } = "USD";
    public LicenseType LicenseType { get; set; } = LicenseType.Personal;
}

public class UpdateLeadSheetDto
{
    public string Title { get; set; } = string.Empty;
    public string Composer { get; set; } = string.Empty;
    public string? Arranger { get; set; }
    public string? Lyricist { get; set; }
    public Genre Genre { get; set; }
    public Category Category { get; set; }
    public string KeySignature { get; set; } = string.Empty;
    public int? Tempo { get; set; }
    public string? TimeSignature { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public int? DurationSeconds { get; set; }
    public string? Description { get; set; }
    public string? ChordProgression { get; set; }
    public string? Form { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";
    public LicenseType LicenseType { get; set; }
}