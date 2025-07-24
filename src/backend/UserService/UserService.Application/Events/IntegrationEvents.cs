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

        // FileStorageService likely uses "userId" not "ownerId"
        [JsonPropertyName("userId")]
        public Guid UserId { get; set; }

        [JsonPropertyName("uploadedAt")]
        public DateTime UploadedAt { get; set; }

        [JsonPropertyName("purpose")]
        public string Purpose { get; set; } = string.Empty;

        [JsonPropertyName("entityType")]
        public string EntityType { get; set; } = string.Empty;

        [JsonPropertyName("entityId")]
        public Guid EntityId { get; set; }
    }

    /// <summary>
    /// Event to publish when user profile image is updated.
    /// </summary>
    public class UserProfileImageUpdatedEvent
    {
        public Guid UserId { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string? PreviousImageUrl { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
