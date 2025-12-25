using System.Text.Json.Serialization;

namespace FileStorageService.Application.Events;

/// <summary>
/// Integration event published when SheetImageService completes processing a sheet music PDF.
/// This event notifies LeadService that thumbnails and preview images have been generated.
/// </summary>
public class SheetPreviewGeneratedEvent
{
    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = "SheetPreviewGeneratedEvent";

    [JsonPropertyName("leadsheetId")]
    public Guid LeadsheetId { get; set; }

    [JsonPropertyName("thumbnailFileId")]
    public Guid? ThumbnailFileId { get; set; }

    [JsonPropertyName("thumbnailObjectKey")]
    public string? ThumbnailObjectKey { get; set; }

    [JsonPropertyName("thumbnailUrl")]
    public string? ThumbnailUrl { get; set; }

    [JsonPropertyName("watermarkedFileId")]
    public Guid? WatermarkedFileId { get; set; }

    [JsonPropertyName("watermarkedObjectKey")]
    public string? WatermarkedObjectKey { get; set; }

    [JsonPropertyName("previewUrls")]
    public Dictionary<string, string> PreviewUrls { get; set; } = new();

    [JsonPropertyName("processedAt")]
    public DateTime ProcessedAt { get; set; }

    [JsonPropertyName("processingDurationMs")]
    public long ProcessingDurationMs { get; set; }

    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("errorMessage")]
    public string? ErrorMessage { get; set; }

    [JsonPropertyName("pageCount")]
    public int? PageCount { get; set; }

    [JsonPropertyName("processorVersion")]
    public string ProcessorVersion { get; set; } = "1.0";
}
