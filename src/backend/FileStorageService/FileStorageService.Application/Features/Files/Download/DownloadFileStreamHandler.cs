using FileStorageService.Application.DTOs.Mappers;
using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Events;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;

using MediatR;

/// <summary>
/// Handles file stream download: validates permissions, retrieves file stream from storage.
/// </summary>
namespace FileStorageService.Application.Features.Files.Download
{
    public class DownloadFileStreamHandler(
        IFileStorageService fileStorageService,
        IMetadataRepository metadataRepository,
        IEventPublisher eventPublisher,
        IUserServiceClient userServiceClient) : IRequestHandler<DownloadFileStreamQuery, FileStreamResult?>
    {
        private readonly IFileStorageService _fileStorageService = fileStorageService;
        private readonly IMetadataRepository _metadataRepository = metadataRepository;
        private readonly IEventPublisher _eventPublisher = eventPublisher;
        private readonly IUserServiceClient _userServiceClient = userServiceClient;

        public async Task<FileStreamResult?> Handle(DownloadFileStreamQuery request, CancellationToken cancellationToken)
        {
            var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId.ToString(), request.AuthToken);

            if (!isAuthorized)
                throw new AccessDeniedException();

            // Retrieve meta-data
            var metadataEntity = await _metadataRepository.GetByIdAsync(request.FileId, cancellationToken);
            if (metadataEntity == null)
                return null;

            // Get file stream from storage
            var objectKey = new ObjectKey(metadataEntity.Path);
            var stream = await _fileStorageService.DownloadFileAsync(objectKey, cancellationToken);

            await _eventPublisher.PublishAsync(new FileAccessedEvent(request.FileId, request.UserId, DateTime.UtcNow), cancellationToken);

            return new FileStreamResult
            {
                Stream = stream,
                ContentType = metadataEntity.ContentType,
                FileName = metadataEntity.Name
            };
        }
    }
}
