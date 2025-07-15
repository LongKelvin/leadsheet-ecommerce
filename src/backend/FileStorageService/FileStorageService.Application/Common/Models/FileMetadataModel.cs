// Ignore Spelling: Metadata

namespace FileStorageService.Application.Common.Models
{
    public class FileMetadataModel
    {
        public string FileId { get; set; }
        public string UserId { get; set; }
        public string LeadSheetId { get; set; }
        public string Name { get; set; }
        public string ContentType { get; set; }
        public long Size { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<string> SharedWith { get; set; }
        public string Path { get; set; }

        public FileMetadataModel()
        {
            FileId = string.Empty;
            UserId = string.Empty;
            LeadSheetId = string.Empty;
            Name = string.Empty;
            ContentType = string.Empty;
            Size = 0;
            CreatedAt = DateTime.MinValue;
            SharedWith = [];
            Path = string.Empty;
        }
    }
}