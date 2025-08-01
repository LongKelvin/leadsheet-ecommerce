namespace UserService.Application.Events
{
    /// <summary>
    /// Event received when FileStorageService successfully uploads a file.
    /// </summary>
    using System.Text.Json.Serialization;



    /// <summary>
    /// Integration event received from FileStorageService when a file upload is completed.
    /// Property names must match exactly what FileStorageService publishes.
    /// </summary>
    public class FileUploadedIntegrationEvent
    {
        [JsonPropertyName("fileId")]
        public Guid FileId { get; set; }

        [JsonPropertyName("objectKey")]
        public string ObjectKey { get; set; } = string.Empty;

        // FileStorageService publishes "ownerId" not "userId"
        [JsonPropertyName("ownerId")]
        public Guid OwnerId { get; set; }

        [JsonPropertyName("uploadedAt")]
        public DateTime UploadedAt { get; set; }

        [JsonPropertyName("purpose")]
        public string Purpose { get; set; } = string.Empty;

        [JsonPropertyName("entityType")]
        public string EntityType { get; set; } = string.Empty;

        [JsonPropertyName("entityId")]
        public Guid EntityId { get; set; }

        // Computed property for domain logic - maps OwnerId to UserId for business context
        public Guid UserId => OwnerId;
    }

    /// <summary>
    /// Event to publish when user profile image is updated.
    /// Uses file ID for proper abstraction instead of direct URLs.
    /// </summary>
    public class UserProfileImageUpdatedEvent
    {
        public Guid UserId { get; set; }
        
        // Use file ID for better abstraction (other services can resolve URLs via FileStorageService)
        public Guid? ProfilePictureFileId { get; set; }
        public Guid? PreviousProfilePictureFileId { get; set; }
        
        // Deprecated: Use ProfilePictureFileId instead for better abstraction
        [Obsolete("Use ProfilePictureFileId instead. Direct URLs create tight coupling with storage implementation.")]
        public string ImageUrl { get; set; } = string.Empty;
        
        [Obsolete("Use PreviousProfilePictureFileId instead. Direct URLs create tight coupling with storage implementation.")]
        public string? PreviousImageUrl { get; set; }
        
        public DateTime UpdatedAt { get; set; }
    }
}
