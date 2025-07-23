using FileStorageService.Domain.Events;
using FileStorageService.Domain.Interfaces;
using FileStorageService.Domain.ValueObjects; // <-- Added using directive here

using MediatR;

// Handles UserDeletedEvent: deletes or reassigns files for the deleted user, publishes FileDeletedEvent if needed.
namespace FileStorageService.Application.Events.Handlers
{
    /// <summary>
    /// Application event for MediatR notification, wraps Domain UserDeletedEvent.
    /// </summary>
    public class UserDeletedNotification(UserDeletedEvent domainEvent) : INotification
    {
        public UserDeletedEvent DomainEvent { get; } = domainEvent;
    }

    public class UserDeletedEventHandler(
        IMetadataRepository metadataRepository,
        IFileStorageService fileStorageService,
        IEventPublisher eventPublisher) : INotificationHandler<UserDeletedNotification>
    {
        private readonly IMetadataRepository _metadataRepository = metadataRepository;
        private readonly IFileStorageService _fileStorageService = fileStorageService;
        private readonly IEventPublisher _eventPublisher = eventPublisher;

        public async Task Handle(UserDeletedNotification notification, CancellationToken cancellationToken)
        {
            var domainEvent = notification.DomainEvent;
            // Get all files owned by the deleted user
            var files = await _metadataRepository.GetFilesForUserAsync(domainEvent.UserId, cancellationToken);
            foreach (var file in files)
            {
                //Delete file from storage
                var objectKey = new ObjectKey(file.Path);
                await _fileStorageService.DeleteFileAsync(objectKey, cancellationToken);
                // Delete meta-data
                await _metadataRepository.DeleteAsync(file.FileId, cancellationToken);
                // Publish FileDeletedEvent
                await _eventPublisher.PublishAsync(new FileDeletedEvent(file.FileId, domainEvent.UserId, domainEvent.DeletedAt), cancellationToken);
            }
        }
    }
}