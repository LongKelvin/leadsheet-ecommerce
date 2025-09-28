using System.Text.Json.Serialization;

namespace LeadService.Application.Events;

/// <summary>
/// Integration event received from FileStorageService when a file upload is completed.
/// Property names must match exactly what FileStorageService publishes.
/// Shared across all services for consistency.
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