using System.Text.Json.Serialization;

namespace LeadService.Application.DTOs;

/// <summary>
/// Response for creating a leadsheet with file upload URLs
/// Enables the complete Draft workflow with direct MinIO uploads
/// </summary>
public class CreateLeadSheetWithUploadResponse
{
    [JsonPropertyName("leadSheet")]
    public LeadSheetDto LeadSheet { get; set; } = null!;
    
    [JsonPropertyName("mainFileUpload")]
    public FileUploadUrlDto? MainFileUpload { get; set; }
    
    [JsonPropertyName("audioPreviewUpload")]
    public FileUploadUrlDto? AudioPreviewUpload { get; set; }
    
    [JsonPropertyName("thumbnailUpload")]
    public FileUploadUrlDto? ThumbnailUpload { get; set; }
}

/// <summary>
/// File upload URL information for direct client uploads
/// </summary>
public class FileUploadUrlDto
{
    [JsonPropertyName("fileId")]
    public Guid FileId { get; set; }
    
    [JsonPropertyName("uploadUrl")]
    public string UploadUrl { get; set; } = string.Empty;
    
    [JsonPropertyName("objectKey")]
    public string ObjectKey { get; set; } = string.Empty;
    
    [JsonPropertyName("expiresAt")]
    public DateTime ExpiresAt { get; set; }
    
    [JsonPropertyName("fileType")]
    public string FileType { get; set; } = string.Empty;
    
    [JsonPropertyName("maxFileSize")]
    public long MaxFileSize { get; set; }
    
    [JsonPropertyName("allowedContentTypes")]
    public string[] AllowedContentTypes { get; set; } = Array.Empty<string>();
}