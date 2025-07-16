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

            // Construct FilePath
            var filePath = new FileStorageService.Domain.ValueObjects.FilePath($"users/{request.UserId}/{Guid.NewGuid()}{System.IO.Path.GetExtension(request.File.Name)}");
            var contentType = new FileStorageService.Domain.ValueObjects.ContentType(request.File.ContentType);
            var fileSize = new FileStorageService.Domain.ValueObjects.FileSize(request.File.Size, System.IO.Path.GetExtension(request.File.Name));

            // Store file
            var fileId = await _fileStorageService.UploadFileAsync(filePath, request.File.Content, contentType, fileSize, cancellationToken);

            // Save metadata
            var leadSheetId = request.LeadSheetId ?? Guid.Empty;
            var metadata = FileMapper.ToMetadataModel(request.File, request.UserId.ToString(), leadSheetId.ToString(), filePath.Value);
            metadata.FileId = fileId;
            metadata.UserId = request.UserId.ToString();
            metadata.LeadSheetId = leadSheetId.ToString();
            metadata.Path = filePath.Value;
            // Save as domain entity
            var metadataEntity = FileMapper.ToDomainEntity(metadata);
            await _metadataRepository.SaveAsync(metadataEntity);

            // Publish event with all required parameters
            var ownerId = request.UserId;

            var fileIdGuid = Guid.Parse(fileId);
            await _eventPublisher.PublishAsync(new FileUploadedEvent(fileIdGuid, filePath.Value, ownerId, DateTime.UtcNow), cancellationToken);

            return FileMapper.ToFileResponseDto(metadata, null);
        }
    }
}