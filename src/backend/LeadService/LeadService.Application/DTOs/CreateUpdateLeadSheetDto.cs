using LeadService.Domain.Enums;

namespace LeadService.Application.DTOs;

public class CreateLeadSheetDto
{
    public string Title { get; set; } = string.Empty;
    public Guid ComposerId { get; set; }
    public Guid? ArrangerId { get; set; }
    public Guid? LyricistId { get; set; }
    public Guid GenreId { get; set; }
    public Guid MusicalKeyId { get; set; }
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
    public Guid ComposerId { get; set; }
    public Guid? ArrangerId { get; set; }
    public Guid? LyricistId { get; set; }
    public Guid GenreId { get; set; }
    public Guid MusicalKeyId { get; set; }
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