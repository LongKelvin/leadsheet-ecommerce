using System.Text.Json.Serialization;

namespace LeadService.Application.Events;

/// <summary>
/// Integration event received from FileStorageService when a file upload is completed.
/// Property names must match exactly what FileStorageService publishes.
/// Enhanced to match the complete event structure from FileStorageService.
/// </summary>
public class FileUploadedIntegrationEvent
{
    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = string.Empty;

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

    [JsonPropertyName("fileName")]
    public string FileName { get; set; } = string.Empty;

    [JsonPropertyName("contentType")]
    public string ContentType { get; set; } = string.Empty;

    [JsonPropertyName("fileSize")]
    public long FileSize { get; set; }

    [JsonPropertyName("storageProvider")]
    public string StorageProvider { get; set; } = string.Empty;

    // Computed property for domain logic - maps OwnerId to UserId for business context
    public Guid UserId => OwnerId;
}