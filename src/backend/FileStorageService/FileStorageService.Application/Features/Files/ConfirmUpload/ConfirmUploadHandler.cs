using FileStorageService.Application.DTOs;
using FileStorageService.Application.Events;
using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Events;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;

using MediatR;

using Microsoft.Extensions.Logging;

namespace FileStorageService.Application.Features.Files.ConfirmUpload;

/// <summary>
/// Handles confirmation of file uploads completed via pre-signed URLs.
/// Updates metadata status and publishes events for cross-service coordination.
/// Enhanced with RabbitMQ integration events for microservices workflow.
/// </summary>
public class ConfirmUploadHandler(
    IFileStorageService fileStorageService,
    IMetadataRepository metadataRepository,
    IEventPublisher eventPublisher,
    IUserServiceClient userServiceClient,
    ILogger<ConfirmUploadHandler> logger) : IRequestHandler<ConfirmUploadCommand, FileResponseDto>
{
    private readonly IFileStorageService _fileStorageService = fileStorageService;
    private readonly IMetadataRepository _metadataRepository = metadataRepository;
    private readonly IEventPublisher _eventPublisher = eventPublisher;
    private readonly IUserServiceClient _userServiceClient = userServiceClient;
    private readonly ILogger<ConfirmUploadHandler> _logger = logger;

    public async Task<FileResponseDto> Handle(ConfirmUploadCommand request, CancellationToken cancellationToken)
    {
        // Validate user authorization
        var isAuthorized = await _userServiceClient.ValidateUserAsync(
            request.UserId.ToString(), request.AuthToken);
        if (!isAuthorized)
            throw new AccessDeniedException("User is not authorized to confirm file uploads.");

        // Get the pending file metadata
        var metadata = await _metadataRepository.GetByIdAsync(request.FileId);
        if (metadata == null)
            throw new Domain.Exceptions.FileNotFoundException($"File metadata not found for ID: {request.FileId}");

        // Verify user owns this file
        if (metadata.OwnerId != request.UserId)
            throw new AccessDeniedException("User does not own this file.");

        // Verify the file actually exists in storage
        var objectKey = new ObjectKey(metadata.Path);
        var fileExists = await _fileStorageService.FileExistsAsync(objectKey, cancellationToken);
        if (!fileExists)
            throw new Domain.Exceptions.FileNotFoundException($"File not found in storage: {metadata.Path}");

        // Update metadata to mark as confirmed/completed
        metadata.MarkAsCompleted(request.ActualFileSize);
        await _metadataRepository.UpdateAsync(metadata, cancellationToken);

        // Determine entity context for event publishing
        var (entityType, entityId) = DetermineEntityContext(metadata);
        var purpose = DeterminePurpose(metadata.Path);

        // Create domain event for internal processing
        var domainEvent = new FileUploadedEvent(
            metadata.FileId,
            metadata.Path,
            metadata.OwnerId,
            DateTime.UtcNow,
            purpose,
            entityType,
            entityId,
            metadata.Size);

        // Publish domain event (for internal domain handlers)
        await _eventPublisher.PublishAsync(domainEvent, cancellationToken);

        // Generate public URL for the uploaded file
        var publicUrl = await _fileStorageService.GetPublicUrlAsync(objectKey, cancellationToken);

        // Create and publish integration event for cross-service communication (RabbitMQ)
        var integrationEvent = FileUploadedIntegrationEvent.FromDomainEvent(
            domainEvent,
            metadata.Name,
            metadata.ContentType,
            request.ActualFileSize ?? 0,
            publicUrl);

        try
        {
            await _eventPublisher.PublishAsync(integrationEvent, cancellationToken);

            _logger.LogInformation(
                "Published FileUploadedIntegrationEvent to RabbitMQ: FileId={FileId}, EntityType={EntityType}, EntityId={EntityId}, Purpose={Purpose}, PublicUrl={PublicUrl}",
                integrationEvent.FileId, integrationEvent.EntityType, integrationEvent.EntityId, integrationEvent.Purpose, integrationEvent.PublicUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish FileUploadedIntegrationEvent to RabbitMQ for FileId={FileId}. Domain processing continues.",
                metadata.FileId);
            // Don't throw - domain operation succeeded, messaging is supplementary
        }

        // Return response
        return new FileResponseDto
        {
            FileId = metadata.FileId,
            ObjectKey = metadata.Path,
            FileName = metadata.Name,
            ContentType = metadata.ContentType,
            MimeType = metadata.ContentType,
            Size = request.ActualFileSize ?? 0,
            CreatedAt = metadata.CreatedAt,
            Purpose = purpose, // Use the already determined purpose
            IsPublic = DetermineIfPublic(metadata.Path)
        };
    }

    private static (string entityType, Guid entityId) DetermineEntityContext(Domain.Entities.FileMetadata metadata)
    {
        // Parse entity context from object key path
        var pathParts = metadata.Path.Split('/');
        if (pathParts.Length >= 2)
        {
            var entityType = pathParts[0];
            if (Guid.TryParse(pathParts[1], out var entityId))
            {
                return (entityType, entityId);
            }
        }

        // Fallback to user context
        return ("user", metadata.OwnerId);
    }

    private static string DeterminePurpose(string objectKeyPath)
    {
        var pathParts = objectKeyPath.Split('/');
        if (pathParts.Length >= 3)
        {
            return pathParts[2]; // The purpose is typically the third segment
        }
        return "general";
    }

    private static bool DetermineIfPublic(string objectKeyPath)
    {
        return objectKeyPath.Contains("/avatar/") ||
               objectKeyPath.Contains("/image/") ||
               objectKeyPath.Contains("/demo-audio/") ||
               objectKeyPath.Contains("/preview-");
    }
}