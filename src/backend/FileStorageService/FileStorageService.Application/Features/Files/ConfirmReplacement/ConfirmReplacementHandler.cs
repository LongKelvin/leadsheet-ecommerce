using MediatR;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Application.DTOs;
using FileStorageService.Domain.Events;
using FileStorageService.Domain.Entities;
using FileStorageService.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace FileStorageService.Application.Features.Files.ConfirmReplacement;

public class ConfirmReplacementHandler : IRequestHandler<ConfirmReplacementCommand, ConfirmReplacementResponseDto>
{
    private readonly IMetadataRepository _metadataRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<ConfirmReplacementHandler> _logger;

    public ConfirmReplacementHandler(
        IMetadataRepository metadataRepository,
        IFileStorageService fileStorageService,
        IEventPublisher eventPublisher,
        ILogger<ConfirmReplacementHandler> logger)
    {
        _metadataRepository = metadataRepository;
        _fileStorageService = fileStorageService;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<ConfirmReplacementResponseDto> Handle(ConfirmReplacementCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Confirming file replacement for file {NewFileId}", request.NewFileId);

        // Get the new file metadata
        var newFile = await _metadataRepository.GetByIdAsync(request.NewFileId, cancellationToken);
        if (newFile == null)
        {
            throw new FileNotFoundException($"New file with ID {request.NewFileId} not found");
        }

        // Check if this is a replacement file by looking for replacement tags
        var replacingTag = newFile.Tags.FirstOrDefault(t => t.StartsWith("replacing:"));
        if (replacingTag == null)
        {
            throw new InvalidOperationException("File is not marked as a replacement file");
        }

        // Extract old file ID from the tag
        var oldFileIdString = replacingTag.Replace("replacing:", "");
        if (!Guid.TryParse(oldFileIdString, out var oldFileId))
        {
            throw new InvalidOperationException("Invalid replacement file tag format");
        }

        var oldFile = await _metadataRepository.GetByIdAsync(oldFileId, cancellationToken);
        if (oldFile == null)
        {
            throw new FileNotFoundException($"Original file with ID {oldFileId} not found");
        }

        // Verify user authorization - user must own both files
        if (newFile.OwnerId != request.UserId && oldFile.OwnerId != request.UserId)
        {
            throw new UnauthorizedAccessException("User not authorized to confirm this replacement");
        }

        try
        {
            // 1. Mark new file as completed and remove replacement tags
            newFile.MarkAsCompleted(newFile.Size);
            
            // Remove replacement tags and add confirmed tag
            var newTags = newFile.Tags.Where(t => !t.StartsWith("replacing:") && !t.Contains("pending")).ToList();
            newTags.Add("replacement:confirmed");
            newTags.Add($"replaced:{oldFileId}");
            
            // Create a new FileMetadata with updated tags (immutable pattern)
            var updatedNewFile = new Domain.Entities.FileMetadata(
                newFile.FileId,
                newFile.OwnerId,
                newFile.LeadSheetId,
                newFile.Name,
                newTags,
                newFile.SharedUserIds,
                newFile.Permissions,
                newFile.CreatedAt,
                newFile.Path,
                newFile.ContentType);
            
            updatedNewFile.SetNameContentTypeSize(newFile.Name, newFile.ContentType, newFile.Size);
            updatedNewFile.MarkAsCompleted(newFile.Size);

            await _metadataRepository.UpdateAsync(updatedNewFile, cancellationToken);

            // 2. Delete old file from storage
            await _fileStorageService.DeleteFileAsync(new Domain.ValueObjects.ObjectKey(oldFile.Path), cancellationToken);
            _logger.LogInformation("Deleted old file from storage: {ObjectKey}", oldFile.Path);

            // 3. Remove old file metadata
            await _metadataRepository.DeleteAsync(oldFileId, cancellationToken);
            _logger.LogInformation("Removed old file metadata: {FileId}", oldFileId);

            // 4. Publish FileReplacedIntegrationEvent
            var integrationEvent = new FileReplacedIntegrationEvent
            {
                NewFileId = newFile.FileId,
                OldFileId = oldFileId,
                NewObjectKey = newFile.Path,
                OldObjectKey = oldFile.Path,
                EntityType = oldFile.LeadSheetId.HasValue ? "leadsheet" : "user",
                EntityId = oldFile.LeadSheetId ?? oldFile.OwnerId,
                Purpose = "main", // Assume main purpose for leadsheet files
                UserId = request.UserId,
                ReplacedAt = DateTime.UtcNow,
                NewFileName = newFile.Name,
                NewContentType = newFile.ContentType,
                NewFileSize = newFile.Size
            };

            await _eventPublisher.PublishAsync(integrationEvent, cancellationToken);
            _logger.LogInformation("Published FileReplacedIntegrationEvent for entity {EntityType}:{EntityId}", 
                integrationEvent.EntityType, integrationEvent.EntityId);

            return new ConfirmReplacementResponseDto
            {
                NewFileId = newFile.FileId,
                OldFileId = oldFileId,
                NewObjectKey = newFile.Path,
                OldObjectKey = oldFile.Path,
                Success = true,
                Message = "File replacement confirmed successfully",
                CompletedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to confirm file replacement for {NewFileId}", request.NewFileId);
            throw;
        }
    }
}