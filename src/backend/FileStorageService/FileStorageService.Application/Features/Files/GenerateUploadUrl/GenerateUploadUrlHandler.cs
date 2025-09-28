using FileStorageService.Application.DTOs;
using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;
using MediatR;

namespace FileStorageService.Application.Features.Files.GenerateUploadUrl;

/// <summary>
/// Handles generation of pre-signed upload URLs for direct client uploads.
/// Critical for Draft workflow where LeadService needs upload URLs before file confirmation.
/// </summary>
public class GenerateUploadUrlHandler(
    IFileStorageService fileStorageService,
    IMetadataRepository metadataRepository,
    IUserServiceClient userServiceClient) : IRequestHandler<GenerateUploadUrlCommand, GenerateUploadUrlResponseDto>
{
    private readonly IFileStorageService _fileStorageService = fileStorageService;
    private readonly IMetadataRepository _metadataRepository = metadataRepository;
    private readonly IUserServiceClient _userServiceClient = userServiceClient;

    public async Task<GenerateUploadUrlResponseDto> Handle(GenerateUploadUrlCommand request, CancellationToken cancellationToken)
    {
        // Validate user authorization
        var isAuthorized = await _userServiceClient.ValidateUserAsync(
            request.UserId.ToString(), request.AuthToken);
        if (!isAuthorized)
            throw new AccessDeniedException("User is not authorized to generate upload URLs.");

        // Generate a unique file ID for this future upload
        var fileId = Guid.NewGuid();

        // Create business-aligned object key
        var objectKey = CreateObjectKey(request, fileId);

        // Create value objects
        var contentType = new ContentType(request.ContentType);
        var uploadExpiry = TimeSpan.FromMinutes(15); // 15 minutes for upload URL validity

        // Generate pre-signed upload URL
        var uploadUrl = await _fileStorageService.GenerateUploadUrlAsync(objectKey, contentType, uploadExpiry, cancellationToken);

        // Create placeholder metadata entry for the pending upload
        var metadata = CreatePendingFileMetadata(request, fileId, objectKey.Value);
        await _metadataRepository.SaveAsync(metadata, cancellationToken);

        // Return response with upload URL and metadata
        return new GenerateUploadUrlResponseDto
        {
            UploadUrl = uploadUrl,
            FileId = fileId,
            ObjectKey = objectKey.Value,
            ExpiresAt = DateTime.UtcNow.Add(uploadExpiry),
            FileName = request.FileName
        };
    }

    private static ObjectKey CreateObjectKey(GenerateUploadUrlCommand request, Guid fileId)
    {
        var extension = Path.GetExtension(request.FileName);
        var purpose = DeterminePurpose(request.Purpose);

        // Create business-aligned object key structure based on entity type
        return request.EntityType.ToLowerInvariant() switch
        {
            "leadsheet" => new ObjectKey($"leadsheets/{request.EntityId}/{purpose}/{fileId}{extension}"),
            "product" => new ObjectKey($"products/{request.EntityId}/{purpose}/{fileId}{extension}"),
            "order" => new ObjectKey($"orders/{request.EntityId}/{purpose}/{fileId}{extension}"),
            "user" => new ObjectKey($"users/{request.EntityId}/{purpose}/{fileId}{extension}"),
            _ => new ObjectKey($"misc/{request.EntityType}/{request.EntityId}/{purpose}/{fileId}{extension}")
        };
    }

    private static string DeterminePurpose(string? purpose)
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

    private static Domain.Entities.FileMetadata CreatePendingFileMetadata(GenerateUploadUrlCommand request, Guid fileId, string objectKey)
    {
        // Create metadata entry with pending status - will be confirmed when upload completes
        var metadata = new Domain.Entities.FileMetadata(
            fileId,
            request.UserId,
            request.EntityType == "leadsheet" ? request.EntityId : null, // leadSheetId
            request.FileName,
            new List<string>(), // tags
            null, // shared users
            null, // permissions
            DateTime.UtcNow,
            objectKey,
            request.ContentType);

        return metadata;
    }
}