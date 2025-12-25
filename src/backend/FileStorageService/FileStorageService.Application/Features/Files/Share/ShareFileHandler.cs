// Ignore Spelling: metadata

using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Events;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;

using MediatR;

/// <summary>
/// Handles file sharing: validates permissions, updates metadata, publishes event.
/// </summary>
namespace FileStorageService.Application.Features.Files.Share
{
    public class ShareFileHandler(
        IMetadataRepository metadataRepository,
        IEventPublisher eventPublisher,
        IUserServiceClient userServiceClient) : IRequestHandler<ShareFileCommand, bool>
    {
        private readonly IMetadataRepository _metadataRepository = metadataRepository;
        private readonly IEventPublisher _eventPublisher = eventPublisher;
        private readonly IUserServiceClient _userServiceClient = userServiceClient;

        public async Task<bool> Handle(ShareFileCommand request, CancellationToken cancellationToken)
        {
            // Validate sharer permissions
            var isAuthorized = await _userServiceClient.ValidateUserAsync(request.SharerUserId.ToString(), request.AuthToken);
            if (!isAuthorized)
                throw new AccessDeniedException();

            // Retrieve metadata
            var metadata = await _metadataRepository.GetByIdAsync(request.FileId, cancellationToken) ?? throw new Domain.Exceptions.FileNotFoundException();


            // Remove FileShareInfo usage, update to use SharedUserIds and Expiration in FileMetadata
            metadata.AddSharedUser(request.RecipientUserId);
            await _metadataRepository.UpdateAsync(metadata, cancellationToken);

            // Publish FileSharedEvent
            // Use correct types for IDs and event parameters
            await _eventPublisher.PublishAsync(new FileSharedEvent(request.FileId, request.SharerUserId, request.RecipientUserId, DateTime.UtcNow, request.Expiration), cancellationToken);

            return true;
        }
    }
}