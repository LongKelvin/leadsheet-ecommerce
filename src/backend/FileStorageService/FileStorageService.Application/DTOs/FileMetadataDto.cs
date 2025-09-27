// Ignore Spelling: Metadata Dto

namespace FileStorageService.Application.DTOs
{
    public class FileMetadataDto
    {
        public string FileId { get; set; }
        public string UserId { get; set; }
        public string LeadSheetId { get; set; }
        public string Name { get; set; }
        public string ContentType { get; set; }
        public long Size { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<FileShareDto> SharedWith { get; set; }

        public FileMetadataDto()
        {
            FileId = string.Empty;
            UserId = string.Empty;
            LeadSheetId = string.Empty;
            Name = string.Empty;
            ContentType = string.Empty;
            Size = 0;
            CreatedAt = DateTime.MinValue;
            SharedWith = [];
        }
    }
}