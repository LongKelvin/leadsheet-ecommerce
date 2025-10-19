using LeadService.Application.DTOs;
using LeadService.Domain.Enums;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.UpdateLeadSheet;

public record UpdateLeadSheetCommand(
    Guid Id,
    string Title,
    Guid ComposerId,
    Guid? ArrangerId,
    Guid? LyricistId,
    Guid GenreId,
    Guid MusicalKeyId,
    DifficultyLevel Difficulty,
    int? Tempo,
    string? TimeSignature,
    int? DurationSeconds,
    string? Description,
    string? ChordProgression,
    string? Form,
    decimal Price,
    string Currency,
    LicenseType LicenseType) : IRequest<LeadSheetDto>;