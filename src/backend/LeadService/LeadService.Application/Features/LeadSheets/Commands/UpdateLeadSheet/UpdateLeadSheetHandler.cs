using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using LeadService.Application.Mappers;
using LeadService.Domain.Entities;
using LeadService.Domain.Exceptions;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Repositories;
using MediatR;

namespace LeadService.Application.Features.LeadSheets.Commands.UpdateLeadSheet;

public class UpdateLeadSheetHandler : IRequestHandler<UpdateLeadSheetCommand, LeadSheetDto>
{
    private readonly ILeadSheetRepository _repository;
    private readonly ILeadSheetPricingRepository _pricingRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IPersonService _personService;
    private readonly IGenreService _genreService;
    private readonly IMusicalKeyService _musicalKeyService;

    public UpdateLeadSheetHandler(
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

        // Validate and get currency
        var currency = await _currencyRepository.GetByCodeAsync(request.Currency, cancellationToken);
        if (currency == null)
            throw new DomainException($"Currency '{request.Currency}' not found");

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

        // Update pricing - get existing pricing or create new one
        var existingPricing = await _pricingRepository.GetActiveByLeadSheetIdAsync(leadSheet.Id, cancellationToken);
        if (existingPricing != null)
        {
            // Update existing pricing
            existingPricing.UpdateBasePrice(request.Price);
            await _pricingRepository.UpdateAsync(existingPricing, cancellationToken);
            
            // Update license type on leadsheet
            leadSheet.UpdateLicenseType(request.LicenseType);
        }
        else
        {
            // Create new pricing if none exists
            var newPricing = LeadSheetPricing.Create(leadSheet.Id, request.Price, currency.Id);
            await _pricingRepository.AddAsync(newPricing, cancellationToken);
            
            // Update license type on leadsheet
            leadSheet.UpdateLicenseType(request.LicenseType);
        }

        // TODO: Update person relationships (composer, arranger, lyricist) if needed
        // This would require additional logic to manage LeadSheetPerson entities

        // TODO: Update genre relationships if needed
        // This would require additional logic to manage LeadSheetGenre entities

        var updatedLeadSheet = await _repository.UpdateAsync(leadSheet, cancellationToken);

        return LeadSheetMapper.ToDto(updatedLeadSheet);
    }
}