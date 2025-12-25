using LeadService.Application.DTOs;
using LeadService.Domain.Enums;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.CreateLeadSheetWithUpload;

/// <summary>
/// Command to create a new leadsheet with file upload URLs
/// Enables complete Draft workflow with FileStorageService integration
/// </summary>
public record CreateLeadSheetWithUploadCommand : IRequest<CreateLeadSheetWithUploadResponse>
{
    public string Title { get; init; } = string.Empty;
    public Guid ComposerId { get; init; }
    public Guid? ArrangerId { get; init; }
    public Guid? LyricistId { get; init; }
    public Guid GenreId { get; init; }
    public Guid MusicalKeyId { get; init; }
    public DifficultyLevel Difficulty { get; init; }
    public int? Tempo { get; init; }
    public string? TimeSignature { get; init; }
    public int? DurationSeconds { get; init; }
    public string? Description { get; init; }
    public string? ChordProgression { get; init; }
    public string? Form { get; init; }
    public decimal Price { get; init; }
    public string Currency { get; init; } = "USD";
    public LicenseType LicenseType { get; init; }
    public Guid CreatedBy { get; init; }
    
    // File upload requirements
    public bool RequireMainFile { get; init; } = true;
    public bool AllowAudioPreview { get; init; } = true;
    public bool AllowThumbnail { get; init; } = true;
}