using System.Text.Json.Serialization;

namespace SheetImageProcessingService.Infrastructure.Messaging.Events;

/// <summary>
/// Integration event received from FileStorageService when a leadsheet file is uploaded.
/// Maps to FileUploadedIntegrationEvent from FileStorageService.
/// </summary>
public record LeadSheetFileUploadedEvent
{
    [JsonPropertyName("eventType")]
    public string EventType { get; init; } = string.Empty;

    [JsonPropertyName("fileId")]
    public Guid FileId { get; init; }

    [JsonPropertyName("objectKey")]
    public string ObjectKey { get; init; } = string.Empty;

    [JsonPropertyName("ownerId")]
    public Guid OwnerId { get; init; }

    [JsonPropertyName("uploadedAt")]
    public DateTime UploadedAt { get; init; }

    [JsonPropertyName("purpose")]
    public string Purpose { get; init; } = string.Empty;

    [JsonPropertyName("entityType")]
    public string EntityType { get; init; } = string.Empty;

    [JsonPropertyName("entityId")]
    public Guid EntityId { get; init; }

    [JsonPropertyName("fileName")]
    public string FileName { get; init; } = string.Empty;

    [JsonPropertyName("contentType")]
    public string ContentType { get; init; } = string.Empty;

    [JsonPropertyName("fileSize")]
    public long FileSize { get; init; }

    [JsonPropertyName("storageProvider")]
    public string StorageProvider { get; init; } = string.Empty;

    [JsonPropertyName("publicUrl")]
    public string PublicUrl { get; init; } = string.Empty;

    /// <summary>
    /// Convenience property - EntityId represents the leadsheet ID when EntityType is "leadsheets"
    /// </summary>
    [JsonIgnore]
    public Guid LeadSheetId => EntityType.Equals("leadsheets", StringComparison.OrdinalIgnoreCase) ? EntityId : Guid.Empty;
}
