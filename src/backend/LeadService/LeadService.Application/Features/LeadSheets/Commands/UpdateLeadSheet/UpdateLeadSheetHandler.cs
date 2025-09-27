using LeadService.Application.DTOs;
using LeadService.Application.Mappers;
using LeadService.Domain.Exceptions;
using LeadService.Domain.Interfaces;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.UpdateLeadSheet;

public class UpdateLeadSheetHandler : IRequestHandler<UpdateLeadSheetCommand, LeadSheetDto>
{
    private readonly ILeadSheetRepository _repository;

    public UpdateLeadSheetHandler(ILeadSheetRepository repository)
    {
        _repository = repository;
    }

    public async Task<LeadSheetDto> Handle(UpdateLeadSheetCommand request, CancellationToken cancellationToken)
    {
        var leadSheet = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (leadSheet == null)
            throw new LeadSheetNotFoundException(request.Id);

        // Update basic information
        leadSheet.UpdateBasicInfo(
            title: request.Title,
            composer: request.Composer,
            arranger: request.Arranger,
            lyricist: request.Lyricist,
            description: request.Description);

        // Update musical properties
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

        // Update pricing
        leadSheet.UpdatePricing(
            basePrice: request.Price,
            currency: request.Currency,
            licenseType: request.LicenseType);

        var updatedLeadSheet = await _repository.UpdateAsync(leadSheet, cancellationToken);

        return LeadSheetMapper.ToDto(updatedLeadSheet);
    }
}