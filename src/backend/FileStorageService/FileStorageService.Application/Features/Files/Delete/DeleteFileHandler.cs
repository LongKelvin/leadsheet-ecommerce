// Ignore Spelling: metadata

using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Events;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects;

using MediatR;

namespace FileStorageService.Application.Features.Files.Delete
{
    /// <summary>
    /// Handles file deletion: validates permissions, deletes file and metadata, publishes event.
    /// </summary>
    public class DeleteFileHandler : IRequestHandler<DeleteFileCommand, bool>
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly IMetadataRepository _metadataRepository;
        private readonly IEventPublisher _eventPublisher;
        private readonly IUserServiceClient _userServiceClient;

        public DeleteFileHandler(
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

        public async Task<bool> Handle(DeleteFileCommand request, CancellationToken cancellationToken)
        {
            // Validate user permissions (owner/admin)
            var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId.ToString(), request.AuthToken);
            if (!isAuthorized)
                throw new AccessDeniedException();

            var metadata = await _metadataRepository.GetByIdAsync(request.FileId) ?? throw new FileStorageService.Domain.Exceptions.FileNotFoundException();

            // Delete file from storage
            var objectKey = ObjectKey.Create(EntityType.Users, request.UserId, FilePurposes.TempUpload, request.FileId, "");
            await _fileStorageService.DeleteFileAsync(objectKey, cancellationToken);

            // Delete metadata
            await _metadataRepository.DeleteAsync(request.FileId);

            // Publish FileDeletedEvent
            await _eventPublisher.PublishAsync(new FileDeletedEvent(request.FileId, request.UserId, DateTime.UtcNow), cancellationToken);

            return true;
        }
    }
}