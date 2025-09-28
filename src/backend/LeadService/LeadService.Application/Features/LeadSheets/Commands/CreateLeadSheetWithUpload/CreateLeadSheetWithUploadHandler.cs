using LeadService.Application.Constants;
using LeadService.Application.DTOs;
using LeadService.Application.DTOs.FileStorage;
using LeadService.Application.Interfaces;
using LeadService.Application.Mappers;
using LeadService.Domain.Entities;
using LeadService.Domain.Enums;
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
        ILogger<CreateLeadSheetWithUploadHandler> logger)
    {
        _repository = repository;
        _fileStorageClient = fileStorageClient;
        _logger = logger;
    }

    public async Task<CreateLeadSheetWithUploadResponse> Handle(CreateLeadSheetWithUploadCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // 1. Create leadsheet in Draft status
            var musicalKeyId = GetMusicalKeyPlaceholder(request.KeySignature);
            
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

            // 2. Save leadsheet (gets ID for file associations)
            var savedLeadSheet = await _repository.AddAsync(leadSheet, cancellationToken);

            _logger.LogInformation("Created leadsheet in Draft status: {LeadSheetId} - {Title}", 
                savedLeadSheet.Id, savedLeadSheet.Title);

            // 3. Generate upload URLs for required files
            var response = new CreateLeadSheetWithUploadResponse
            {
                LeadSheet = LeadSheetMapper.ToDto(savedLeadSheet)
            };

            // Main PDF file (always required)
            if (request.RequireMainFile)
            {
                var mainFileUpload = await GenerateUploadUrl(savedLeadSheet.Id, "main", cancellationToken);
                if (mainFileUpload != null)
                {
                    response.MainFileUpload = mainFileUpload;
                    
                    // Add temporary file reference to domain
                    savedLeadSheet.AddTemporaryFile(FileType.MainPdf, mainFileUpload.ObjectKey, "main.pdf");
                }
            }

            // Audio preview (optional)
            if (request.AllowAudioPreview)
            {
                var audioUpload = await GenerateUploadUrl(savedLeadSheet.Id, "audio", cancellationToken);
                if (audioUpload != null)
                {
                    response.AudioPreviewUpload = audioUpload;
                    savedLeadSheet.AddTemporaryFile(FileType.AudioPreview, audioUpload.ObjectKey, "preview.mp3");
                }
            }

            // Thumbnail (optional)
            if (request.AllowThumbnail)
            {
                var thumbnailUpload = await GenerateUploadUrl(savedLeadSheet.Id, "thumbnail", cancellationToken);
                if (thumbnailUpload != null)
                {
                    response.ThumbnailUpload = thumbnailUpload;
                    savedLeadSheet.AddTemporaryFile(FileType.Thumbnail, thumbnailUpload.ObjectKey, "thumbnail.jpg");
                }
            }

            // 4. Update leadsheet with temporary file references
            await _repository.UpdateAsync(savedLeadSheet, cancellationToken);

            _logger.LogInformation("Generated upload URLs for leadsheet {LeadSheetId}: Main={HasMain}, Audio={HasAudio}, Thumbnail={HasThumb}",
                savedLeadSheet.Id, response.MainFileUpload != null, response.AudioPreviewUpload != null, response.ThumbnailUpload != null);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating leadsheet with upload URLs: {Title}", request.Title);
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

    private static Guid GetMusicalKeyPlaceholder(string keySignature)
    {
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

    private class FileTypeConfig
    {
        public string[] AllowedContentTypes { get; set; } = Array.Empty<string>();
        public long MaxFileSize { get; set; }
        public FileType FileType { get; set; }
    }
}