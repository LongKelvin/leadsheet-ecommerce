using LeadService.Application.Constants;
using LeadService.Application.DTOs;
using LeadService.Application.DTOs.FileStorage;
using LeadService.Application.Interfaces;
using LeadService.Application.Mappers;
using LeadService.Domain.Entities;
using LeadService.Domain.Enums;
using LeadService.Domain.Exceptions;
using LeadService.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LeadService.Application.Features.LeadSheets.Commands.CreateLeadSheetWithUpload;

/// <summary>
/// Handler for creating leadsheets with integrated file upload URLs
/// Implements the complete Draft workflow following UserService patterns
/// </summary>
public class CreateLeadSheetWithUploadHandler : IRequestHandler<CreateLeadSheetWithUploadCommand, CreateLeadSheetWithUploadResponse>
{
    private readonly ILeadSheetRepository _repository;
    private readonly IFileStorageClient _fileStorageClient;
    private readonly IPersonService _personService;
    private readonly IGenreService _genreService;
    private readonly IMusicalKeyService _musicalKeyService;
    private readonly ILogger<CreateLeadSheetWithUploadHandler> _logger;

    // File type configurations
    private static readonly Dictionary<string, FileTypeConfig> FileTypeConfigs = new()
    {
        ["main"] = new FileTypeConfig
        {
            AllowedContentTypes = new[] { "application/pdf" },
            MaxFileSize = 10 * 1024 * 1024, // 10MB
            FileType = FileType.MainPdf
        },
        ["audio"] = new FileTypeConfig
        {
            AllowedContentTypes = new[] { "audio/mpeg", "audio/wav", "audio/mp4" },
            MaxFileSize = 25 * 1024 * 1024, // 25MB
            FileType = FileType.AudioPreview
        },
        ["thumbnail"] = new FileTypeConfig
        {
            AllowedContentTypes = new[] { "image/jpeg", "image/png", "image/webp" },
            MaxFileSize = 5 * 1024 * 1024, // 5MB
            FileType = FileType.Thumbnail
        }
    };

    public CreateLeadSheetWithUploadHandler(
        ILeadSheetRepository repository,
        IFileStorageClient fileStorageClient,
        IPersonService personService,
        IGenreService genreService,
        IMusicalKeyService musicalKeyService,
        ILogger<CreateLeadSheetWithUploadHandler> logger)
    {
        _repository = repository;
        _fileStorageClient = fileStorageClient;
        _personService = personService;
        _genreService = genreService;
        _musicalKeyService = musicalKeyService;
        _logger = logger;
    }

    public async Task<CreateLeadSheetWithUploadResponse> Handle(CreateLeadSheetWithUploadCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // 1. Validate reference data exists
            var composer = await _personService.GetByIdAsync(request.ComposerId, cancellationToken);
            if (composer == null)
                throw new DomainException($"Composer with ID {request.ComposerId} not found");

            var genre = await _genreService.GetByIdAsync(request.GenreId, cancellationToken);
            if (genre == null)
                throw new DomainException($"Genre with ID {request.GenreId} not found");

            var musicalKey = await _musicalKeyService.GetByIdAsync(request.MusicalKeyId, cancellationToken);
            if (musicalKey == null)
                throw new DomainException($"Musical key with ID {request.MusicalKeyId} not found");
            
            // 2. Create leadsheet in Draft status (metadata only - NO FILE OPERATIONS)
            var leadSheet = LeadSheet.Create(
                title: request.Title,
                composerName: composer.Name, // Use composer name from Person entity
                musicalKeyId: request.MusicalKeyId,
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
                    musicalKeyId: request.MusicalKeyId,
                    difficulty: request.Difficulty,
                    tempo: request.Tempo,
                    timeSignature: request.TimeSignature,
                    durationSeconds: request.DurationSeconds,
                    chordProgression: request.ChordProgression,
                    form: request.Form);
            }

            // 2. Save leadsheet - SINGLE DATABASE OPERATION (no concurrency issues)
            var savedLeadSheet = await _repository.AddAsync(leadSheet, cancellationToken);

            _logger.LogInformation("Created draft leadsheet: {LeadSheetId} - {Title}", 
                savedLeadSheet.Id, savedLeadSheet.Title);

            // 3. Return response with leadsheet metadata only
            // Frontend will handle file uploads separately via FileStorageService
            var response = new CreateLeadSheetWithUploadResponse
            {
                LeadSheet = LeadSheetMapper.ToDto(savedLeadSheet),
                // No file upload URLs - will be generated by FileStorageService
                MainFileUpload = null,
                AudioPreviewUpload = null,
                ThumbnailUpload = null
            };

            _logger.LogInformation("Draft leadsheet created successfully: {LeadSheetId}. Use FileStorageService for file uploads.", 
                savedLeadSheet.Id);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating draft leadsheet: {Title}", request.Title);
            throw;
        }
    }

    private async Task<FileUploadUrlDto?> GenerateUploadUrl(Guid leadSheetId, string purpose, CancellationToken cancellationToken)
    {
        try
        {
            if (!FileTypeConfigs.TryGetValue(purpose, out var config))
            {
                _logger.LogWarning("Unknown file purpose: {Purpose}", purpose);
                return null;
            }

            var uploadRequest = new GenerateUploadUrlRequestDto
            {
                FileName = $"{purpose}.{GetDefaultExtension(purpose)}",
                ContentType = config.AllowedContentTypes.First(),
                Purpose = purpose,
                EntityType = FileConstants.EntityTypes.LeadSheet,
                EntityId = leadSheetId,
                FileSize = config.MaxFileSize
            };

            var uploadResponse = await _fileStorageClient.GenerateUploadUrlAsync(uploadRequest, cancellationToken);

            return new FileUploadUrlDto
            {
                FileId = uploadResponse.FileId,
                UploadUrl = uploadResponse.UploadUrl,
                ObjectKey = uploadResponse.ObjectKey,
                ExpiresAt = uploadResponse.ExpiresAt,
                FileType = purpose,
                MaxFileSize = config.MaxFileSize,
                AllowedContentTypes = config.AllowedContentTypes
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate upload URL for leadsheet {LeadSheetId}, purpose {Purpose}", 
                leadSheetId, purpose);
            return null;
        }
    }

    private static string GetDefaultExtension(string purpose) => purpose switch
    {
        "main" => "pdf",
        "audio" => "mp3", 
        "thumbnail" => "jpg",
        _ => "bin"
    };

    private class FileTypeConfig
    {
        public string[] AllowedContentTypes { get; set; } = Array.Empty<string>();
        public long MaxFileSize { get; set; }
        public FileType FileType { get; set; }
    }
}