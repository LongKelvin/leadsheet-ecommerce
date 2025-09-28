using LeadService.Application.DTOs;
using LeadService.Domain.Enums;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.CreateDraftLeadSheet;

/// <summary>
/// Command to create a LeadSheet in Draft status
/// This follows the proper microservices workflow where:
/// 1. Create LeadSheet metadata in Draft status (this command)
/// 2. Request presigned URLs from FileStorageService
/// 3. Upload files directly to MinIO storage
/// 4. Confirm uploads with FileStorageService
/// 5. FileStorageService publishes events to update LeadSheet to Ready status
/// </summary>
public class CreateDraftLeadSheetCommand : IRequest<CreateDraftLeadSheetResponse>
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
    public string? Copyright { get; set; }
    public string? Publisher { get; set; }
    public Guid CreatedBy { get; set; }
}