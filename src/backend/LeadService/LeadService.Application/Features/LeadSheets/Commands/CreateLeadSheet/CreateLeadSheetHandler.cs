using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using LeadService.Application.Mappers;
using LeadService.Domain.Entities;
using LeadService.Domain.Interfaces;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.CreateLeadSheet;

public class CreateLeadSheetHandler : IRequestHandler<CreateLeadSheetCommand, LeadSheetDto>
{
    private readonly ILeadSheetRepository _repository;
    private readonly IMusicalKeyService _musicalKeyService;

    public CreateLeadSheetHandler(
        ILeadSheetRepository repository, 
        IMusicalKeyService musicalKeyService)
    {
        _repository = repository;
        _musicalKeyService = musicalKeyService;
    }

    public async Task<LeadSheetDto> Handle(CreateLeadSheetCommand request, CancellationToken cancellationToken)
    {
        // Look up the musical key using the service
        var musicalKey = await _musicalKeyService.GetByKeySignatureAsync(request.KeySignature, cancellationToken);
        var musicalKeyId = musicalKey?.Id ?? Guid.Empty;
        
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
    

}