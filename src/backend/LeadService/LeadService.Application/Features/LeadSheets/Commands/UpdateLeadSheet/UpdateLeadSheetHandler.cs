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
    private readonly IPersonService _personService;
    private readonly IGenreService _genreService;
    private readonly IMusicalKeyService _musicalKeyService;

    public UpdateLeadSheetHandler(
        ILeadSheetRepository repository,
        IPersonService personService,
        IGenreService genreService,
        IMusicalKeyService musicalKeyService)
    {
        _repository = repository;
        _personService = personService;
        _genreService = genreService;
        _musicalKeyService = musicalKeyService;
    }

    public async Task<LeadSheetDto> Handle(UpdateLeadSheetCommand request, CancellationToken cancellationToken)
    {
        var leadSheet = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (leadSheet == null)
            throw new LeadSheetNotFoundException(request.Id);

        // Validate reference data exists
        var composer = await _personService.GetByIdAsync(request.ComposerId, cancellationToken);
        if (composer == null)
            throw new DomainException($"Composer with ID {request.ComposerId} not found");

        var genre = await _genreService.GetByIdAsync(request.GenreId, cancellationToken);
        if (genre == null)
            throw new DomainException($"Genre with ID {request.GenreId} not found");

        var musicalKey = await _musicalKeyService.GetByIdAsync(request.MusicalKeyId, cancellationToken);
        if (musicalKey == null)
            throw new DomainException($"Musical key with ID {request.MusicalKeyId} not found");

        // Update basic information
        leadSheet.UpdateBasicInfo(
            title: request.Title,
            description: request.Description);

        // Update musical properties
        leadSheet.UpdateMusicalProperties(
            musicalKeyId: request.MusicalKeyId,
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

        // TODO: Update person relationships (composer, arranger, lyricist) if needed
        // This would require additional logic to manage LeadSheetPerson entities

        // TODO: Update genre relationships if needed
        // This would require additional logic to manage LeadSheetGenre entities

        var updatedLeadSheet = await _repository.UpdateAsync(leadSheet, cancellationToken);

        return LeadSheetMapper.ToDto(updatedLeadSheet);
    }
}