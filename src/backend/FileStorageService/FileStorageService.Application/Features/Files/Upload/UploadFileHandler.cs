// Ignore Spelling: metadata

using FileStorageService.Application.Common.Models;
using FileStorageService.Application.DTOs;
using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Events;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;

using MediatR;

using Microsoft.Extensions.Options;

namespace FileStorageService.Application.Features.Files.Upload;

/// <summary>
/// Handles file upload with improved object key design and domain patterns.
/// </summary>
public class UploadFileHandler(
    IFileStorageService fileStorageService,
    IMetadataRepository metadataRepository,
    IEventPublisher eventPublisher,
    IUserServiceClient userServiceClient,
    IOptions<ServiceUrlsOptions> serviceUrlsOptions) : IRequestHandler<UploadFileCommand, FileResponseDto>
{
    private readonly IFileStorageService _fileStorageService = fileStorageService;
    private readonly IMetadataRepository _metadataRepository = metadataRepository;
    private readonly IEventPublisher _eventPublisher = eventPublisher;
    private readonly IUserServiceClient _userServiceClient = userServiceClient;
    private readonly ServiceUrlsOptions _serviceUrls = serviceUrlsOptions.Value;

    public async Task<FileResponseDto> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        // Validate user authorization
        var isAuthorized = await _userServiceClient.ValidateUserAsync(
            request.UserId.ToString(), request.AuthToken);
        if (!isAuthorized)
            throw new AccessDeniedException("User is not authorized to upload files.");

        // Generate a unique file ID (GUID) for this file
        var fileId = Guid.NewGuid();

        // Determine entity context
        var (entityType, entityId) = DetermineEntityContext(request);

        // Create business-aligned object key
        var objectKey = CreateObjectKey(request, fileId, entityType, entityId);

        // Create value objects for upload
        var contentType = new ContentType(request.File.ContentType);
        var fileSize = new FileSize(request.File.Size, Path.GetExtension(request.File.Name));

        // Store file in MinIO using the improved object key
        await _fileStorageService.UploadFileAsync(objectKey, request.File.Content, contentType, fileSize, cancellationToken);

        // Generate public URL for the uploaded file
        var publicUrl = await _fileStorageService.GetPublicUrlAsync(objectKey, cancellationToken);

        // Create and save meta-data
        var metadata = CreateFileMetadata(request, fileId, objectKey.Value);
        await _metadataRepository.SaveAsync(metadata, cancellationToken);

        // Publish domain event with business context
        await _eventPublisher.PublishAsync(
            new FileUploadedEvent(
                fileId,
                objectKey.Value,
                request.UserId,
                DateTime.UtcNow,
                request.Purpose ?? "general",
                entityType,
                entityId,
                request.File.Size),
            cancellationToken);

        // Return response with new properties including publicUrl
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
            IsPublic = DetermineIfPublic(request.Purpose),
            Url = GenerateAccessUrl(fileId, request.Purpose, _serviceUrls.ApiGateway),
            PublicUrl = publicUrl  // Add publicUrl to response
        };
    }

    private static (string entityType, Guid entityId) DetermineEntityContext(UploadFileCommand request)
    {
        // Use explicit EntityType and EntityId if provided
        if (!string.IsNullOrEmpty(request.EntityType) && request.EntityId.HasValue)
        {
            return (request.EntityType, request.EntityId.Value);
        }

        // Fall back to legacy properties for backward compatibility
        if (request.LeadSheetId.HasValue)
        {
            return ("leadsheet", request.LeadSheetId.Value);
        }

        if (request.ProductId.HasValue)
        {
            return ("product", request.ProductId.Value);
        }

        if (request.OrderId.HasValue)
        {
            return ("order", request.OrderId.Value);
        }

        // Default to user context
        return ("user", request.UserId);
    }

    private static ObjectKey CreateObjectKey(UploadFileCommand request, Guid fileId, string entityType, Guid entityId)
    {
        var extension = Path.GetExtension(request.File.Name);
        var purpose = DeterminePurpose(request.Purpose);

        // Create business-aligned object key structure based on entity type
        return entityType.ToLowerInvariant() switch
        {
            "leadsheet" or "leadsheets" => new ObjectKey($"leadsheets/{entityId}/{purpose}/{fileId}{extension}"),
            "product" or "products" => new ObjectKey($"products/{entityId}/{purpose}/{fileId}{extension}"),
            "order" or "orders" => new ObjectKey($"orders/{entityId}/{purpose}/{fileId}{extension}"),
            "user" or "users" => new ObjectKey($"users/{entityId}/{purpose}/{fileId}{extension}"),
            _ => new ObjectKey($"misc/{entityType}/{entityId}/{purpose}/{fileId}{extension}")
        };
    }

    private static string DeterminePurpose(string? purpose)
    {
        if (string.IsNullOrWhiteSpace(purpose))
            return "general";

        var purposeLower = purpose.ToLowerInvariant();

        // Support hierarchical purposes (e.g., "preview/page1", "preview/page2")
        if (purposeLower.StartsWith("preview/"))
            return purpose.ToLowerInvariant();

        return purposeLower switch
        {
            "avatar" => "avatar",
            "audio" => "audio",
            "midi" => "midi",
            "main" => "main",
            "watermarked" => "watermarked",
            "thumbnail" => "thumbnail",
            "preview" => "preview",
            "preview-image" => "preview-image",
            "preview-pdf" => "preview-pdf",
            "image" => "image",
            "demo-audio" => "demo-audio",
            "delivery" => "delivery",
            "temp" => "temp",
            _ => "general"
        };
    }

    private static bool DetermineIfPublic(string? purpose)
    {
        return purpose?.ToLowerInvariant() switch
        {
            "image" => true,
            "demo-audio" => true,
            "preview-image" => true,
            "preview-pdf" => true,
            "thumbnail" => true,
            "preview" => true,
            "avatar" => true,  // Add avatar as public
            _ => false
        };
    }

    private static string? GenerateAccessUrl(Guid fileId, string? purpose, string apiGatewayBaseUrl)
    {
        // For avatar files, generate public URL. For other files, return null (secure URL should be requested separately)
        if (purpose?.ToLowerInvariant() == "avatar")
        {
            return $"{apiGatewayBaseUrl}/api/files/public/{fileId}";
        }

        return null;
    }

    private static Domain.Entities.FileMetadata CreateFileMetadata(UploadFileCommand request, Guid fileId, string objectKey)
    {
        var metadata = new Domain.Entities.FileMetadata(
            fileId,
            request.UserId,
            request.LeadSheetId,
            request.File.Name,
            request.Tags, // tags
            null, // shared users
            null, // permissions
            DateTime.UtcNow,
            objectKey,
            request.File.ContentType);

        return metadata;
    }
}