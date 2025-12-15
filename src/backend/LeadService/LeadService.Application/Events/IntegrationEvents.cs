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

    /// <summary>
    /// Public URL to access the file (CDN URL or presigned URL).
    /// REQUIRED field from FileStorageService - always populated.
    /// Used to cache URL in LeadSheet entity for zero-latency frontend access.
    /// </summary>
    [JsonPropertyName("publicUrl")]
    public string PublicUrl { get; set; } = null!;

    // Computed property for domain logic - maps OwnerId to UserId for business context
    public Guid UserId => OwnerId;
}

/// <summary>
/// Integration event received from FileStorageService when a file is replaced.
/// Handles direct LeadSheetFile updates without modifying the LeadSheet entity.
/// </summary>
public class FileReplacedIntegrationEvent
{
    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = "FileReplaced";
    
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

/// <summary>
/// Integration event received from SheetImageProcessingService when sheet music processing is completed.
/// Contains thumbnail and preview information generated from the uploaded PDF.
/// This event structure matches exactly what SheetImageProcessingService publishes.
/// </summary>
public class SheetPreviewGeneratedEvent
{
    /// <summary>
    /// ID of the leadsheet that was processed
    /// </summary>
    [JsonPropertyName("leadSheetId")]
    public Guid LeadSheetId { get; set; }

    /// <summary>
    /// Object key for the thumbnail image in MinIO (e.g., "leadsheets/{id}/thumbnail/thumbnail.png")
    /// </summary>
    [JsonPropertyName("thumbnailKey")]
    public string ThumbnailKey { get; set; } = string.Empty;

    /// <summary>
    /// List of object keys for preview page images in MinIO
    /// (e.g., ["leadsheets/{id}/previews/preview_1.png", "leadsheets/{id}/previews/preview_2.png"])
    /// </summary>
    [JsonPropertyName("previewKeys")]
    public List<string> PreviewKeys { get; set; } = new();

    /// <summary>
    /// Timestamp when the previews were generated
    /// </summary>
    [JsonPropertyName("generatedAt")]
    public DateTime GeneratedAt { get; set; }

    /// <summary>
    /// Total number of pages in the PDF
    /// </summary>
    [JsonPropertyName("totalPages")]
    public int TotalPages { get; set; }
}