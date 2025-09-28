using LeadService.Domain.Enums;

namespace LeadService.Application.DTOs;

/// <summary>
/// Request DTO for creating a LeadSheet in Draft status
/// Following the microservices workflow where metadata is created first,
/// then files are uploaded separately through FileStorageService
/// </summary>
public class CreateDraftLeadSheetDto
{
    public string Title { get; set; } = string.Empty;
    public string Composer { get; set; } = string.Empty;
    public string? Arranger { get; set; }
    public string? Lyricist { get; set; }
    public Genre Genre { get; set; }
    public Category Category { get; set; } = Category.Jazz;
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
    public string? Copyright { get; set; }
    public string? Publisher { get; set; }
}

/// <summary>
/// Response DTO for Draft LeadSheet creation
/// Provides the created LeadSheet ID for subsequent file upload operations
/// </summary>
public class CreateDraftLeadSheetResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Composer { get; set; } = string.Empty;
    public LeadSheetStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    
    /// <summary>
    /// Instructions for the next steps in the workflow
    /// </summary>
    public string NextSteps { get; set; } = "Use leadSheetId to request presigned upload URLs from FileStorageService";
    
    /// <summary>
    /// URL to get presigned upload URLs for this leadsheet
    /// </summary>
    public string PresignUrlEndpoint { get; set; } = "/api/files/leadsheet/presign";
}