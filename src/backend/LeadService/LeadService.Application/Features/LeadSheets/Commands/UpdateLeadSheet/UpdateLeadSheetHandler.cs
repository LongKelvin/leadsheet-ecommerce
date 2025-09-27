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

        // Get musical key ID from the key signature
        var musicalKeyId = GetMusicaKeyPlaceholder(request.KeySignature);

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