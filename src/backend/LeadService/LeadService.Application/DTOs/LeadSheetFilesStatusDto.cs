using System.Text.Json.Serialization;

namespace LeadService.Application.DTOs;

/// <summary>
/// Status information for leadsheet file uploads
/// Used to track upload progress and enable UI state management
/// </summary>
public class LeadSheetFilesStatusDto
{
    [JsonPropertyName("leadSheetId")]
    public Guid LeadSheetId { get; set; }
    
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
    
    [JsonPropertyName("hasMainFile")]
    public bool HasMainFile { get; set; }
    
    [JsonPropertyName("hasAudioPreview")]
    public bool HasAudioPreview { get; set; }
    
    [JsonPropertyName("hasThumbnail")]
    public bool HasThumbnail { get; set; }
    
    [JsonPropertyName("canTransitionToReady")]
    public bool CanTransitionToReady { get; set; }
    
    [JsonPropertyName("canPublish")]
    public bool CanPublish { get; set; }
    
    [JsonPropertyName("lastUpdated")]
    public DateTime LastUpdated { get; set; }
    
    [JsonPropertyName("files")]
    public List<FileStatusDto> Files { get; set; } = new();
}

/// <summary>
/// Individual file status information
/// </summary>
public class FileStatusDto
{
    [JsonPropertyName("fileType")]
    public string FileType { get; set; } = string.Empty;
    
    [JsonPropertyName("fileName")]
    public string? FileName { get; set; }
    
    [JsonPropertyName("isConfirmed")]
    public bool IsConfirmed { get; set; }
    
    [JsonPropertyName("isTemporary")]
    public bool IsTemporary { get; set; }
    
    [JsonPropertyName("uploadedAt")]
    public DateTime? UploadedAt { get; set; }
    
    [JsonPropertyName("fileSize")]
    public long? FileSize { get; set; }
    
    [JsonPropertyName("downloadUrl")]
    public string? DownloadUrl { get; set; }
}