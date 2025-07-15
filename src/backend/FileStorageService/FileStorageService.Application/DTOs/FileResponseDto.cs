// Ignore Spelling: Dto

namespace FileStorageService.Application.DTOs
{
    public class FileResponseDto
    {
        public string FileId { get; set; }
        public string Name { get; set; }
        public string ContentType { get; set; }
        public long Size { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Url { get; set; } // Pre-signed or SAS URL

        public FileResponseDto()
        {
            FileId = string.Empty;
            Name = string.Empty;
            ContentType = string.Empty;
            CreatedAt = DateTime.MinValue;
            Url = string.Empty;
        }
    }
}