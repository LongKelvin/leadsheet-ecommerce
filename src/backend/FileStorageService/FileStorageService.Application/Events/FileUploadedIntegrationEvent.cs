using System.Text.Json.Serialization;

namespace FileStorageService.Application.Events;

/// <summary>
/// Integration event published to RabbitMQ when a file upload is confirmed.
/// Consumed by other services (like LeadService) to update entity states.
/// </summary>
public class FileUploadedIntegrationEvent
{
    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = "FileUploadedEvent";

    [JsonPropertyName("fileId")]
    public Guid FileId { get; set; }

    [JsonPropertyName("objectKey")]
    public string ObjectKey { get; set; } = string.Empty;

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
    public string StorageProvider { get; set; } = "MinIO";

    /// <summary>
    /// Public URL to access the file (CDN URL or presigned URL).
    /// REQUIRED field - always populated for frontend caching.
    /// Null-forgiving operator ensures compile-time contract enforcement.
    /// </summary>
    [JsonPropertyName("publicUrl")]
    public string PublicUrl { get; set; } = null!;

    /// <summary>
    /// Create integration event from domain event
    /// </summary>
    public static FileUploadedIntegrationEvent FromDomainEvent(
        Domain.Events.FileUploadedEvent domainEvent,
        string fileName,
        string contentType,
        long fileSize,
        string publicUrl)
    {
        return new FileUploadedIntegrationEvent
        {
            EventType = "FileUploadedEvent",
            FileId = domainEvent.FileId,
            ObjectKey = domainEvent.ObjectKey,
            OwnerId = domainEvent.OwnerId,
            UploadedAt = domainEvent.UploadedAt,
            Purpose = domainEvent.Purpose,
            EntityType = domainEvent.EntityType,
            EntityId = domainEvent.EntityId,
            FileName = fileName,
            ContentType = contentType,
            FileSize = fileSize,
            StorageProvider = "MinIO",
            PublicUrl = publicUrl
        };
    }
}