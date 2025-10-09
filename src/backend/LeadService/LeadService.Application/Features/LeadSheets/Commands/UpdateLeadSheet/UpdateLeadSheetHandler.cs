using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using LeadService.Application.Mappers;
using LeadService.Domain.Exceptions;
using LeadService.Domain.Interfaces;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.UpdateLeadSheet;

public class UpdateLeadSheetHandler : IRequestHandler<UpdateLeadSheetCommand, LeadSheetDto>
{
    private readonly ILeadSheetRepository _repository;
    private readonly IMusicalKeyService _musicalKeyService;

    public UpdateLeadSheetHandler(
        ILeadSheetRepository repository, 
        IMusicalKeyService musicalKeyService)
    {
        _repository = repository;
        _musicalKeyService = musicalKeyService;
    }

    public async Task<LeadSheetDto> Handle(UpdateLeadSheetCommand request, CancellationToken cancellationToken)
    {
        var leadSheet = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (leadSheet == null)
            throw new LeadSheetNotFoundException(request.Id);

        // Get musical key ID from the key signature using service
        var musicalKey = await _musicalKeyService.GetByKeySignatureAsync(request.KeySignature, cancellationToken);
        var musicalKeyId = musicalKey?.Id ?? Guid.Empty;

        // Update basic information
        leadSheet.UpdateBasicInfo(
            title: request.Title,
            description: request.Description);

        // Update musical properties
        leadSheet.UpdateMusicalProperties(
            musicalKeyId: musicalKeyId,
            difficulty: request.Difficulty,
            tempo: request.Tempo,
            timeSignature: request.TimeSignature,
            durationSeconds: request.DurationSeconds,
            chordProgression: request.ChordProgression,
            form: request.Form);

        // Update pricing
        leadSheet.UpdatePricing(
            basePrice: request.Price,
            currency: request.Currency,
            licenseType: request.LicenseType);

        var updatedLeadSheet = await _repository.UpdateAsync(leadSheet, cancellationToken);

        return LeadSheetMapper.ToDto(updatedLeadSheet);
    }
    

}