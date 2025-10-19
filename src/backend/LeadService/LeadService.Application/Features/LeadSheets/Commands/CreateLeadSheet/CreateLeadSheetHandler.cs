using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using LeadService.Application.Mappers;
using LeadService.Domain.Entities;
using LeadService.Domain.Enums;
using LeadService.Domain.Exceptions;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Repositories;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.CreateLeadSheet;

public class CreateLeadSheetHandler : IRequestHandler<CreateLeadSheetCommand, LeadSheetDto>
{
    private readonly ILeadSheetRepository _repository;
    private readonly ILeadSheetPricingRepository _pricingRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IPersonService _personService;
    private readonly IGenreService _genreService;
    private readonly IMusicalKeyService _musicalKeyService;

    public CreateLeadSheetHandler(
        ILeadSheetRepository repository,
        ILeadSheetPricingRepository pricingRepository,
        ICurrencyRepository currencyRepository,
        IPersonService personService,
        IGenreService genreService,
        IMusicalKeyService musicalKeyService)
    {
        _repository = repository;
        _pricingRepository = pricingRepository;
        _currencyRepository = currencyRepository;
        _personService = personService;
        _genreService = genreService;
        _musicalKeyService = musicalKeyService;
    }

    public async Task<LeadSheetDto> Handle(CreateLeadSheetCommand request, CancellationToken cancellationToken)
    {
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

        // Validate and get currency
        var currency = await _currencyRepository.GetByCodeAsync(request.Currency, cancellationToken);
        if (currency == null)
            throw new DomainException($"Currency '{request.Currency}' not found");
        
        var leadSheet = LeadSheet.CreateWithoutPricing(
            title: request.Title,
            composerName: composer.Name, // Use composer name from Person entity
            musicalKeyId: request.MusicalKeyId,
            difficulty: request.Difficulty,
            createdBy: request.CreatedBy,
            description: request.Description);

        // Create pricing entity separately
        var pricing = LeadSheetPricing.Create(
            leadSheet.Id,
            request.Price,
            currency.Id);

        // Link pricing to leadsheet and set license type
        leadSheet.SetPricing(pricing, request.LicenseType);

        // Add composer relationship
        var composerRelation = LeadSheetPerson.Create(
            leadSheet.Id, 
            request.ComposerId, 
            PersonRole.Composer, 
            isPrimary: true);
        leadSheet.AddPerson(composerRelation);

        // Add primary genre relationship
        var genreRelation = LeadSheetGenre.CreatePrimary(
            leadSheet.Id, 
            request.GenreId, 
            request.CreatedBy);
        leadSheet.AddGenre(genreRelation);

        // Add arranger if provided
        if (request.ArrangerId.HasValue)
        {
            var arranger = await _personService.GetByIdAsync(request.ArrangerId.Value, cancellationToken);
            if (arranger != null)
            {
                var arrangerRelation = LeadSheetPerson.Create(
                    leadSheet.Id, 
                    request.ArrangerId.Value, 
                    PersonRole.Arranger, 
                    isPrimary: true);
                leadSheet.AddPerson(arrangerRelation);
            }
        }

        // Add lyricist if provided
        if (request.LyricistId.HasValue)
        {
            var lyricist = await _personService.GetByIdAsync(request.LyricistId.Value, cancellationToken);
            if (lyricist != null)
            {
                var lyricistRelation = LeadSheetPerson.Create(
                    leadSheet.Id, 
                    request.LyricistId.Value, 
                    PersonRole.Lyricist, 
                    isPrimary: true);
                leadSheet.AddPerson(lyricistRelation);
            }
        }

        // Update musical properties if provided
        if (request.Tempo.HasValue || !string.IsNullOrWhiteSpace(request.TimeSignature) || 
            request.DurationSeconds.HasValue || !string.IsNullOrWhiteSpace(request.ChordProgression) || 
            !string.IsNullOrWhiteSpace(request.Form))
        {
            leadSheet.UpdateMusicalProperties(
                musicalKeyId: request.MusicalKeyId,
                difficulty: request.Difficulty,
                tempo: request.Tempo,
                timeSignature: request.TimeSignature,
                durationSeconds: request.DurationSeconds,
                chordProgression: request.ChordProgression,
                form: request.Form);
        }

        var savedLeadSheet = await _repository.AddAsync(leadSheet, cancellationToken);
        await _pricingRepository.AddAsync(pricing, cancellationToken);

        return LeadSheetMapper.ToDto(savedLeadSheet);
    }
}