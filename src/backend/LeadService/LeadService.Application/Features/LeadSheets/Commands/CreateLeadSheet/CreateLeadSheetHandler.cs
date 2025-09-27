using LeadService.Application.DTOs;
using LeadService.Application.Mappers;
using LeadService.Domain.Entities;
using LeadService.Domain.Interfaces;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.CreateLeadSheet;

public class CreateLeadSheetHandler : IRequestHandler<CreateLeadSheetCommand, LeadSheetDto>
{
    private readonly ILeadSheetRepository _repository;

    public CreateLeadSheetHandler(ILeadSheetRepository repository)
    {
        _repository = repository;
    }

    public async Task<LeadSheetDto> Handle(CreateLeadSheetCommand request, CancellationToken cancellationToken)
    {
        // For now, use a placeholder Guid for musical key - this will need proper service lookup later
        var musicalKeyId = GetMusicaKeyPlaceholder(request.KeySignature);
        
        var leadSheet = LeadSheet.Create(
            title: request.Title,
            composerName: request.Composer,
            musicalKeyId: musicalKeyId,
            difficulty: request.Difficulty,
            createdBy: request.CreatedBy,
            description: request.Description,
            basePrice: request.Price,
            currency: request.Currency,
            licenseType: request.LicenseType);

        // Update musical properties if provided
        if (request.Tempo.HasValue || !string.IsNullOrWhiteSpace(request.TimeSignature) || 
            request.DurationSeconds.HasValue || !string.IsNullOrWhiteSpace(request.ChordProgression) || 
            !string.IsNullOrWhiteSpace(request.Form))
        {
            leadSheet.UpdateMusicalProperties(
                musicalKeyId: musicalKeyId,
                difficulty: request.Difficulty,
                tempo: request.Tempo,
                timeSignature: request.TimeSignature,
                durationSeconds: request.DurationSeconds,
                chordProgression: request.ChordProgression,
                form: request.Form);
        }

        var savedLeadSheet = await _repository.AddAsync(leadSheet, cancellationToken);

        return LeadSheetMapper.ToDto(savedLeadSheet);
    }
    
    private static Guid GetMusicaKeyPlaceholder(string keySignature)
    {
        // TODO: Replace with proper service lookup once musical key repository is implemented
        // This is a temporary mapping to allow compilation
        return keySignature?.ToLowerInvariant() switch
        {
            "c" => new Guid("00000001-0000-0000-0000-000000000000"),
            "g" => new Guid("00000002-0000-0000-0000-000000000000"),
            "d" => new Guid("00000003-0000-0000-0000-000000000000"),
            "a" => new Guid("00000004-0000-0000-0000-000000000000"),
            "e" => new Guid("00000005-0000-0000-0000-000000000000"),
            "b" => new Guid("00000006-0000-0000-0000-000000000000"),
            "f#" => new Guid("00000007-0000-0000-0000-000000000000"),
            "f" => new Guid("00000008-0000-0000-0000-000000000000"),
            "bb" => new Guid("00000009-0000-0000-0000-000000000000"),
            "eb" => new Guid("0000000A-0000-0000-0000-000000000000"),
            "ab" => new Guid("0000000B-0000-0000-0000-000000000000"),
            "db" => new Guid("0000000C-0000-0000-0000-000000000000"),
            _ => Guid.Empty
        };
    }
}