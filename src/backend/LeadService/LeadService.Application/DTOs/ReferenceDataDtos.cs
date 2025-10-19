namespace LeadService.Application.DTOs;

public class GenreDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int DisplayOrder { get; set; }
}

public class MusicalKeyDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string KeyLetter { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public int SharpsFlats { get; set; }
    public bool IsActive { get; set; }
}

public class MusicianDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public int? BirthYear { get; set; }
    public int? DeathYear { get; set; }
    public string? Nationality { get; set; }
    public string? Website { get; set; }
    public bool IsComposer { get; set; }
    public bool IsArranger { get; set; }
    public bool IsProducer { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class TimeSignatureDto
{
    public Guid Id { get; set; }
    public int Numerator { get; set; }
    public int Denominator { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int DisplayOrder { get; set; }
}

public class DifficultyLevelDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Level { get; set; }
    public bool IsActive { get; set; }
    public int DisplayOrder { get; set; }
}

// Request DTOs
public class CreateMusicianRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public int? BirthYear { get; set; }
    public int? DeathYear { get; set; }
    public string? Nationality { get; set; }
    public string? Website { get; set; }
    public bool IsComposer { get; set; }
    public bool IsArranger { get; set; }
    public bool IsProducer { get; set; }
}

public class SearchMusiciansRequest
{
    public string Query { get; set; } = string.Empty;
    public int Take { get; set; } = 10;
    public int Skip { get; set; } = 0;
}