using FileStorageService.Application.DTOs;
using FileStorageService.Domain.Entities;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;

namespace FileStorageService.Application.Features.Files.ReplaceFile;

/// <summary>
/// Handler for file replacement operations
/// </summary>
public class ReplaceFileHandler : IRequestHandler<ReplaceFileCommand, ReplaceFileResponseDto>
{
    private readonly IFileStorageService _fileStorageService;
    private readonly IMetadataRepository _metadataRepository;
    private readonly ILogger<ReplaceFileHandler> _logger;

    public ReplaceFileHandler(
        IFileStorageService fileStorageService,
        IMetadataRepository metadataRepository,
        ILogger<ReplaceFileHandler> logger)
    {
        _fileStorageService = fileStorageService;
        _metadataRepository = metadataRepository;
        _logger = logger;
    }

    public async Task<ReplaceFileResponseDto> Handle(ReplaceFileCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing file replacement request for file {ExistingFileId}", request.ExistingFileId);

        // 1. Validate the existing file exists and user has access
        var existingFile = await _metadataRepository.GetByIdAsync(Guid.Parse(request.ExistingFileId), cancellationToken);
        if (existingFile == null)
        {
            throw new FileNotFoundException($"File with ID {request.ExistingFileId} not found");
        }

        if (existingFile.OwnerId != request.UserId)
        {
            throw new UnauthorizedAccessException("You don't have permission to replace this file");
        }

        // 2. Generate new file ID and object key using existing pattern
        var newFileId = Guid.NewGuid();
        
        // Create object key following the same pattern as the existing file
        var extension = Path.GetExtension(request.NewFileName);
        var objectKey = CreateObjectKey(existingFile, newFileId, extension);

        // 3. Generate presigned URL for the new file
        var presignedUrl = await _fileStorageService.GenerateUploadUrlAsync(
            objectKey,
            new ContentType(request.ContentType),
            TimeSpan.FromMinutes(15),
            cancellationToken
        );

        // 4. Create new file metadata with replacement tracking tags
        var replacementTags = new List<string>
        {
            "replacement:pending",
            $"replacing:{request.ExistingFileId}",
            "temporary"
        };

        var newFileMetadata = new FileMetadata(
            newFileId,
            request.UserId,
            existingFile.LeadSheetId,
            request.NewFileName,
            replacementTags,
            null, // shared users
            null, // permissions
            DateTime.UtcNow,
            objectKey.Value,
            request.ContentType
        );
        
        newFileMetadata.SetNameContentTypeSize(request.NewFileName, request.ContentType, request.FileSize);

        // 5. Save the new file metadata
        await _metadataRepository.SaveAsync(newFileMetadata, cancellationToken);

        _logger.LogInformation("Generated replacement file {NewFileId} for existing file {ExistingFileId}", 
            newFileId, request.ExistingFileId);

        return new ReplaceFileResponseDto
        {
            NewFileId = newFileId.ToString(),
            UploadUrl = presignedUrl,
            ObjectKey = objectKey.Value,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            ConfirmUploadUrl = "/api/files/replace/confirm",
            Instructions = "1. PUT file to uploadUrl, 2. Call confirmUploadUrl with newFileId to complete replacement"
        };
    }

    /// <summary>
    /// Create object key that follows the same pattern as the existing file
    /// </summary>
    private static ObjectKey CreateObjectKey(FileMetadata existingFile, Guid newFileId, string extension)
    {
        // Extract pattern from existing file's path and create new one with same structure
        var existingPath = existingFile.Path;
        var pathParts = existingPath.Split('/');
        
        if (pathParts.Length >= 3)
        {
            // Replace the filename part with new file ID
            pathParts[^1] = $"{newFileId}{extension}";
            return new ObjectKey(string.Join("/", pathParts));
        }
        
        // Fallback: create new path based on leadsheet pattern
        if (existingFile.LeadSheetId.HasValue)
        {
            return new ObjectKey($"leadsheets/{existingFile.LeadSheetId}/main/{newFileId}{extension}");
        }
        
        // Default pattern
        return new ObjectKey($"files/{existingFile.OwnerId}/{newFileId}{extension}");
    }
}