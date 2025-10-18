using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using LeadService.Domain.Entities;
using LeadService.Domain.Enums;
using LeadService.Domain.Exceptions;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LeadService.Application.Features.LeadSheets.Commands.CreateDraftLeadSheet;

/// <summary>
/// Handler for creating LeadSheets in Draft status
/// This implements the proper microservices workflow by creating only metadata
/// without any file operations that could cause concurrency issues
/// </summary>
public class CreateDraftLeadSheetHandler : IRequestHandler<CreateDraftLeadSheetCommand, CreateDraftLeadSheetResponse>
{
    private readonly ILeadSheetRepository _leadSheetRepository;
    private readonly ILeadSheetPricingRepository _pricingRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IPersonService _personService;
    private readonly IGenreService _genreService;
    private readonly IMusicalKeyService _musicalKeyService;
    private readonly ILogger<CreateDraftLeadSheetHandler> _logger;

    public CreateDraftLeadSheetHandler(
        ILeadSheetRepository leadSheetRepository,
        ILeadSheetPricingRepository pricingRepository,
        ICurrencyRepository currencyRepository,
        IPersonService personService,
        IGenreService genreService,
        IMusicalKeyService musicalKeyService,
        ILogger<CreateDraftLeadSheetHandler> logger)
    {
        _leadSheetRepository = leadSheetRepository;
        _pricingRepository = pricingRepository;
        _currencyRepository = currencyRepository;
        _personService = personService;
        _genreService = genreService;
        _musicalKeyService = musicalKeyService;
        _logger = logger;
    }

    public async Task<CreateDraftLeadSheetResponse> Handle(CreateDraftLeadSheetCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating Draft LeadSheet: {Title} with composer ID {ComposerId} for user {UserId}",
            request.Title, request.ComposerId, request.CreatedBy);

        try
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

            // Create LeadSheet entity in Draft status (without pricing parameters)
            var leadSheet = LeadSheet.CreateWithoutPricing(
                request.Title,
                composer.Name, // Use composer name from Person entity
                request.MusicalKeyId,
                request.Difficulty,
                request.CreatedBy,
                request.Description);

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

            // Single database operation - no entity tracking conflicts
            await _leadSheetRepository.AddAsync(leadSheet, cancellationToken);
            await _pricingRepository.AddAsync(pricing, cancellationToken);

            _logger.LogInformation("Successfully created Draft LeadSheet {LeadSheetId}: {Title} in {Status} status",
                leadSheet.Id, request.Title, leadSheet.Status);

            // Return response with next steps guidance
            return new CreateDraftLeadSheetResponse
            {
                Id = leadSheet.Id,
                Title = leadSheet.Title,
                ComposerName = composer.Name,
                GenreName = genre.Name,
                MusicalKeyName = musicalKey.Name,
                Status = leadSheet.Status,
                CreatedAt = leadSheet.CreatedAt,
                CreatedBy = leadSheet.CreatedBy,
                NextSteps = $"Use leadSheetId '{leadSheet.Id}' to request presigned upload URLs from FileStorageService",
                PresignUrlEndpoint = "/api/files/leadsheet/presign"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create Draft LeadSheet: {Title} for user {UserId}",
                request.Title, request.CreatedBy);
            throw;
        }
    }
}