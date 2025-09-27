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
        var leadSheet = LeadSheet.Create(
            title: request.Title,
            composer: request.Composer,
            genre: request.Genre,
            category: request.Category,
            keySignature: request.KeySignature,
            difficulty: request.Difficulty,
            createdBy: request.CreatedBy,
            arranger: request.Arranger,
            lyricist: request.Lyricist,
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
                genre: request.Genre,
                category: request.Category,
                keySignature: request.KeySignature,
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
}