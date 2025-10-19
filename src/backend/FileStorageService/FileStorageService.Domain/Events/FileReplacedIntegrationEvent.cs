using System.Text.Json.Serialization;

namespace FileStorageService.Domain.Events;

public class FileReplacedIntegrationEvent
{
    [JsonPropertyName("eventId")]
    public Guid EventId { get; set; } = Guid.NewGuid();
    
    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = "FileReplaced";
    
    [JsonPropertyName("occurredAt")]
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    
    [JsonPropertyName("newFileId")]
    public Guid NewFileId { get; set; }
    
    [JsonPropertyName("oldFileId")]
    public Guid OldFileId { get; set; }
    
    [JsonPropertyName("newObjectKey")]
    public string NewObjectKey { get; set; } = string.Empty;
    
    [JsonPropertyName("oldObjectKey")]
    public string OldObjectKey { get; set; } = string.Empty;
    
    [JsonPropertyName("entityType")]
    public string EntityType { get; set; } = string.Empty;
    
    [JsonPropertyName("entityId")]
    public Guid EntityId { get; set; }
    
    [JsonPropertyName("purpose")]
    public string Purpose { get; set; } = string.Empty;
    
    [JsonPropertyName("userId")]
    public Guid UserId { get; set; }
    
    [JsonPropertyName("replacedAt")]
    public DateTime ReplacedAt { get; set; }
    
    [JsonPropertyName("newFileName")]
    public string NewFileName { get; set; } = string.Empty;
    
    [JsonPropertyName("newContentType")]
    public string NewContentType { get; set; } = string.Empty;
    
    
    [JsonPropertyName("newFileSize")]
    public long NewFileSize { get; set; }
    
    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}