// Ignore Spelling: Dto

namespace FileStorageService.Application.DTOs;

public class FileResponseDto
{
    public Guid FileId { get; set; }
    public string ObjectKey { get; set; }
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public string MimeType { get; set; }
    public long Size { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Url { get; set; } // Pre-signed or SAS URL
    public string? Purpose { get; set; }
    public bool IsPublic { get; set; }

    public FileResponseDto()
    {
        FileId = Guid.Empty;
        ObjectKey = string.Empty;
        FileName = string.Empty;
        ContentType = string.Empty;
        MimeType = string.Empty;
        CreatedAt = DateTime.MinValue;
        Url = string.Empty;
    }
}