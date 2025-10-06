using LeadService.Application.DTOs;
using LeadService.Application.Interfaces;
using LeadService.Domain.Entities;
using LeadService.Domain.Exceptions;
using LeadService.Domain.Interfaces;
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
    private readonly IMusicalKeyService _musicalKeyService;
    private readonly ILogger<CreateDraftLeadSheetHandler> _logger;

    public CreateDraftLeadSheetHandler(
        ILeadSheetRepository leadSheetRepository,
        IMusicalKeyService musicalKeyService,
        ILogger<CreateDraftLeadSheetHandler> logger)
    {
        _leadSheetRepository = leadSheetRepository;
        _musicalKeyService = musicalKeyService;
        _logger = logger;
    }

    public async Task<CreateDraftLeadSheetResponse> Handle(CreateDraftLeadSheetCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating Draft LeadSheet: {Title} by {Composer} for user {UserId}",
            request.Title, request.Composer, request.CreatedBy);

        try
        {
            // Resolve the musical key ID
            var musicalKey = await _musicalKeyService.GetByKeySignatureAsync(request.KeySignature, cancellationToken);
            if (musicalKey == null)
            {
                _logger.LogWarning("Musical key '{KeySignature}' not found, using default C Major", request.KeySignature);
                musicalKey = await _musicalKeyService.GetByKeySignatureAsync("C Major", cancellationToken);
            }

            var musicalKeyId = musicalKey?.Id ?? throw new DomainException("Unable to resolve musical key. Please ensure musical keys are properly seeded in the database.");
            
            // Create LeadSheet entity in Draft status
            // No file operations - eliminates concurrency issues
            var leadSheet = LeadSheet.Create(
                request.Title,
                request.Composer,
                musicalKeyId,
                request.Difficulty,
                request.CreatedBy,
                request.Description,
                request.Price,
                request.Currency,
                request.LicenseType);

            // Update musical properties if provided
            if (request.Tempo.HasValue || !string.IsNullOrWhiteSpace(request.TimeSignature) || 
                request.DurationSeconds.HasValue || !string.IsNullOrWhiteSpace(request.ChordProgression) || 
                !string.IsNullOrWhiteSpace(request.Form))
            {
                leadSheet.UpdateMusicalProperties(
                    musicalKeyId: musicalKeyId, // Use the resolved key ID
                    difficulty: request.Difficulty,
                    tempo: request.Tempo,
                    timeSignature: request.TimeSignature,
                    durationSeconds: request.DurationSeconds,
                    chordProgression: request.ChordProgression,
                    form: request.Form);
            }

            // Single database operation - no entity tracking conflicts
            await _leadSheetRepository.AddAsync(leadSheet, cancellationToken);

            _logger.LogInformation("Successfully created Draft LeadSheet {LeadSheetId}: {Title} in {Status} status",
                leadSheet.Id, request.Title, leadSheet.Status);

            // Return response with next steps guidance
            return new CreateDraftLeadSheetResponse
            {
                Id = leadSheet.Id,
                Title = leadSheet.Title,
                Composer = request.Composer, // Use the requested composer name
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