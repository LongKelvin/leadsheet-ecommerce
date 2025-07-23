using FileStorageService.Application.DTOs;
using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Events;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;
using MediatR;

namespace FileStorageService.Application.Features.Files.Upload;

/// <summary>
/// Handles file upload with improved object key design and domain patterns.
/// </summary>
public class UploadFileHandler : IRequestHandler<UploadFileCommand, FileResponseDto>
{
    private readonly IFileStorageService _fileStorageService;
    private readonly IMetadataRepository _metadataRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly IUserServiceClient _userServiceClient;

    public UploadFileHandler(
        IFileStorageService fileStorageService,
        IMetadataRepository metadataRepository,
        IEventPublisher eventPublisher,
        IUserServiceClient userServiceClient)
    {
        _fileStorageService = fileStorageService;
        _metadataRepository = metadataRepository;
        _eventPublisher = eventPublisher;
        _userServiceClient = userServiceClient;
    }

    public async Task<FileResponseDto> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        // Validate user authorization
        var isAuthorized = await _userServiceClient.ValidateUserAsync(
            request.UserId.ToString(), request.AuthToken);
        if (!isAuthorized)
            throw new AccessDeniedException("User is not authorized to upload files.");

        // Generate a unique file ID (GUID) for this file
        var fileId = Guid.NewGuid();

        // Create business-aligned object key
        var objectKey = CreateObjectKey(request, fileId);

        // Create value objects for upload
        var contentType = new ContentType(request.File.ContentType);
        var fileSize = new FileSize(request.File.Size, Path.GetExtension(request.File.Name));

        // Store file in MinIO using the improved object key
        await _fileStorageService.UploadFileAsync(objectKey, request.File.Content, contentType, fileSize, cancellationToken);

        // Create and save metadata
        var metadata = CreateFileMetadata(request, fileId, objectKey.Value);
        await _metadataRepository.SaveAsync(metadata, cancellationToken);

        // Publish domain event
        await _eventPublisher.PublishAsync(
            new FileUploadedEvent(fileId, objectKey.Value, request.UserId, DateTime.UtcNow), 
            cancellationToken);

        // Return response with new properties
        return new FileResponseDto
        {
            FileId = fileId,
            ObjectKey = objectKey.Value,
            FileName = request.File.Name,
            ContentType = request.File.ContentType,
            MimeType = request.File.ContentType,
            Size = request.File.Size,
            CreatedAt = DateTime.UtcNow,
            Purpose = request.Purpose ?? "general",
            IsPublic = DetermineIfPublic(request.Purpose)
        };
    }

    private ObjectKey CreateObjectKey(UploadFileCommand request, Guid fileId)
    {
        var extension = Path.GetExtension(request.File.Name);
        
        // Create business-aligned object key structure
        if (request.LeadSheetId.HasValue)
        {
            return new ObjectKey($"leadsheets/{request.LeadSheetId.Value}/{DeterminePurpose(request.Purpose)}/{fileId}{extension}");
        }
        
        if (request.ProductId.HasValue)
        {
            return new ObjectKey($"products/{request.ProductId.Value}/{DeterminePurpose(request.Purpose)}/{fileId}{extension}");
        }
        
        if (request.OrderId.HasValue)
        {
            return new ObjectKey($"orders/{request.OrderId.Value}/{DeterminePurpose(request.Purpose)}/{fileId}{extension}");
        }

        // Default to user context
        return new ObjectKey($"users/{request.UserId}/{DeterminePurpose(request.Purpose)}/{fileId}{extension}");
    }

    private string DeterminePurpose(string? purpose)
    {
        return purpose?.ToLowerInvariant() switch
        {
            "avatar" => "avatar",
            "audio" => "audio", 
            "midi" => "midi",
            "main" => "main",
            "watermarked" => "watermarked",
            "preview-image" => "preview-image",
            "preview-pdf" => "preview-pdf",
            "image" => "image",
            "demo-audio" => "demo-audio",
            "delivery" => "delivery",
            "temp" => "temp",
            _ => "general"
        };
    }

    private bool DetermineIfPublic(string? purpose)
    {
        return purpose?.ToLowerInvariant() switch
        {
            "image" => true,
            "demo-audio" => true,
            "preview-image" => true,
            "preview-pdf" => true,
            _ => false
        };
    }

    private Domain.Entities.FileMetadata CreateFileMetadata(UploadFileCommand request, Guid fileId, string objectKey)
    {
        var metadata = new Domain.Entities.FileMetadata(
            fileId,
            request.UserId,
            request.LeadSheetId,
            request.File.Name,
            null, // tags
            null, // shared users
            null, // permissions
            DateTime.UtcNow,
            objectKey,
            request.File.ContentType);

        return metadata;
    }
}