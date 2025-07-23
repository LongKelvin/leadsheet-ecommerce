using FileStorageService.Application.DTOs;
using FileStorageService.Application.DTOs.Mappers;
using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Events;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;

using MediatR;

/// <summary>
/// Handles file upload: validates, stores, saves metadata, publishes event.
/// </summary>
namespace FileStorageService.Application.Features.Files.Upload
{
    public class UploadFileHandler : IRequestHandler<UploadFileCommand, FileResponseDto>
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly IMetadataRepository _metadataRepository;
        private readonly IEventPublisher _eventPublisher;
        private readonly IUserServiceClient _userServiceClient;
        private readonly ILeadSheetServiceClient _leadSheetServiceClient;

        public UploadFileHandler(
            IFileStorageService fileStorageService,
            IMetadataRepository metadataRepository,
            IEventPublisher eventPublisher,
            IUserServiceClient userServiceClient,
            ILeadSheetServiceClient leadSheetServiceClient)
        {
            _fileStorageService = fileStorageService;
            _metadataRepository = metadataRepository;
            _eventPublisher = eventPublisher;
            _userServiceClient = userServiceClient;
            _leadSheetServiceClient = leadSheetServiceClient;
        }

        public async Task<FileResponseDto> Handle(UploadFileCommand request, CancellationToken cancellationToken)
        {
            var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId.ToString(), request.AuthToken);
            if (!isAuthorized)
                throw new AccessDeniedException();

            // Generate a unique file ID (GUID) for this file
            var fileId = Guid.NewGuid();

            // Construct FilePath using the generated fileId
            var filePath = new FileStorageService.Domain.ValueObjects.FilePath($"users/{request.UserId}/{fileId}{System.IO.Path.GetExtension(request.File.Name)}");
            var contentType = new FileStorageService.Domain.ValueObjects.ContentType(request.File.ContentType);
            var fileSize = new FileStorageService.Domain.ValueObjects.FileSize(request.File.Size, System.IO.Path.GetExtension(request.File.Name));

            // Store file - the returned value is likely the file path, not the ID
            var storedFilePath = await _fileStorageService.UploadFileAsync(filePath, request.File.Content, contentType, fileSize, cancellationToken);

            // Save metadata using our generated GUID as the file ID
            var leadSheetId = request.LeadSheetId ?? Guid.Empty;
            Common.Models.FileMetadataModel? metadata = FileMapper.ToMetadataModel(request.File, request.UserId.ToString(), leadSheetId.ToString(), filePath.Value);

            // Use the generated GUID as the file ID, not the returned path
            metadata.FileId = fileId.ToString();
            metadata.UserId = request.UserId.ToString();
            metadata.LeadSheetId = leadSheetId.ToString();
            metadata.Path = storedFilePath;

            // Save as domain entity
            var metadataEntity = FileMapper.ToDomainEntity(metadata);
            await _metadataRepository.SaveAsync(metadataEntity, cancellationToken);

            // Publish event with the proper GUID
            var ownerId = request.UserId;
            await _eventPublisher.PublishAsync(new FileUploadedEvent(fileId, filePath.Value, ownerId, DateTime.UtcNow), cancellationToken);

            return FileMapper.ToFileResponseDto(metadata, metadata.Path);
        }
    }
}