// Ignore Spelling: Dto

namespace FileStorageService.Application.DTOs
{
    public class FileListItemDto
    {
        public string FileId { get; set; }
        public string Name { get; set; }
        public string ContentType { get; set; }
        public long Size { get; set; }
        public DateTime CreatedAt { get; set; }

        public FileListItemDto()
        {
            FileId = string.Empty;
            Name = string.Empty;
            ContentType = string.Empty;
        }
    }
}