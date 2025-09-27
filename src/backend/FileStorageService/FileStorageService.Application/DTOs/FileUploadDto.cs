// DTO for file upload input.

// Ignore Spelling: Dto

namespace FileStorageService.Application.DTOs
{
    public class FileUploadDto
    {
        public string Name { get; set; }
        public string ContentType { get; set; }
        public long Size { get; set; }
        public Stream Content { get; set; }

        public FileUploadDto()
        {
            Name = string.Empty;
            ContentType = string.Empty;
            Content = Stream.Null; // Initialize Content with a non-null default value
        }
    }
}