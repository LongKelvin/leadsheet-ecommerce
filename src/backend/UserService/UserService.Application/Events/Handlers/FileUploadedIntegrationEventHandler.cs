using Microsoft.Extensions.Logging;

using UserService.Application.Constants;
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
                // Use constants for business logic validation
                if (!string.Equals(eventData.EntityType, FileConstants.EntityTypes.User, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(eventData.Purpose, FileConstants.UserFilePurposes.Avatar, StringComparison.OrdinalIgnoreCase))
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

                //// Check if this is the expected upload (temporary reference should exist)
                //if (string.IsNullOrEmpty(user.Profile.ProfilePictureUrl) ||
                //    !user.Profile.ProfilePictureUrl.StartsWith("temp:"))
                //{
                //    _logger.LogWarning("No temporary avatar reference found for user {UserId}. Current: {CurrentUrl}",
                //        eventData.UserId, user.Profile.ProfilePictureUrl);
                //    return;
                //}

                user.Profile ??= new Domain.Entities.UserProfile();

                // Store file ID for proper abstraction (not direct URL/ObjectKey)
                var previousFileId = user.Profile.ProfilePictureFileId;
                user.Profile.ProfilePictureFileId = eventData.FileId;
                user.Profile.UpdatedAt = DateTime.UtcNow;
                
                // Keep deprecated field for backward compatibility during migration
                #pragma warning disable CS0618 // Type or member is obsolete
                user.Profile.ProfilePictureUrl = eventData.ObjectKey;
                #pragma warning restore CS0618

                _userRepository.Update(user);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // Publish user profile updated event with file ID (not direct URL)
                await _messagePublisher.PublishAsync(new UserProfileImageUpdatedEvent
                {
                    UserId = eventData.UserId,
                    ProfilePictureFileId = eventData.FileId,
                    PreviousProfilePictureFileId = previousFileId,
                    UpdatedAt = DateTime.UtcNow,
                    
                    // Populate deprecated fields for backward compatibility during migration
                    #pragma warning disable CS0618 // Type or member is obsolete
                    ImageUrl = eventData.ObjectKey,
                    PreviousImageUrl = previousFileId?.ToString() // Will be null if no previous file
                    #pragma warning restore CS0618
                });

                _logger.LogInformation("User profile image updated successfully. UserId: {UserId}, FileId: {FileId}, ObjectKey: {ObjectKey}",
                    eventData.UserId, eventData.FileId, eventData.ObjectKey);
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