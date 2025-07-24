using Microsoft.Extensions.Logging;
using UserService.Application.Events;
using UserService.Application.Interfaces;
using UserService.Domain.Interfaces;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Application.Events.Handlers
{
    /// <summary>
    /// Handles FileUploadedIntegrationEvent from FileStorageService to update user profile image URL.
    /// </summary>
    public class FileUploadedIntegrationEventHandler
    {
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMessagePublisher _messagePublisher;
        private readonly ILogger<FileUploadedIntegrationEventHandler> _logger;

        public FileUploadedIntegrationEventHandler(
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IMessagePublisher messagePublisher,
            ILogger<FileUploadedIntegrationEventHandler> logger)
        {
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _messagePublisher = messagePublisher;
            _logger = logger;
        }

        public async Task HandleAsync(FileUploadedIntegrationEvent eventData, CancellationToken cancellationToken = default)
        {
            try
            {
                // Only handle avatar uploads for users
                if (eventData.EntityType != "user" || eventData.Purpose != "avatar")
                {
                    _logger.LogDebug("Ignoring file upload event - not a user avatar. EntityType: {EntityType}, Purpose: {Purpose}", 
                        eventData.EntityType, eventData.Purpose);
                    return;
                }

                // Find user with temporary avatar reference
                var user = await _userRepository.GetUserByIdAsync(eventData.UserId, u => u.Profile!);
                if (user?.Profile == null)
                {
                    _logger.LogWarning("User or profile not found for avatar update: {UserId}", eventData.UserId);
                    return;
                }

                // Check if this is the expected upload (temporary reference should exist)
                if (string.IsNullOrEmpty(user.Profile.ProfilePictureUrl) || 
                    !user.Profile.ProfilePictureUrl.StartsWith("temp:"))
                {
                    _logger.LogWarning("No temporary avatar reference found for user {UserId}. Current: {CurrentUrl}", 
                        eventData.UserId, user.Profile.ProfilePictureUrl);
                    return;
                }

                // Update profile with actual object key
                var previousImageUrl = user.Profile.ProfilePictureUrl;
                user.Profile.ProfilePictureUrl = eventData.ObjectKey;
                user.Profile.UpdatedAt = DateTime.UtcNow;

                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Publish user profile updated event
                await _messagePublisher.PublishAsync(new UserProfileImageUpdatedEvent
                {
                    UserId = eventData.UserId,
                    ImageUrl = eventData.ObjectKey,
                    PreviousImageUrl = previousImageUrl.StartsWith("temp:") ? null : previousImageUrl,
                    UpdatedAt = DateTime.UtcNow
                });

                _logger.LogInformation("User profile image updated successfully. UserId: {UserId}, ObjectKey: {ObjectKey}", 
                    eventData.UserId, eventData.ObjectKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling file uploaded event for user avatar. UserId: {UserId}, FileId: {FileId}", 
                    eventData.UserId, eventData.FileId);
                throw;
            }
        }
    }
}
