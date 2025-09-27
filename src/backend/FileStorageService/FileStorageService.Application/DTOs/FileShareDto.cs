// DTO for file sharing info.

// Ignore Spelling: Dto Timestamp

namespace FileStorageService.Application.DTOs
{
    public class FileShareDto
    {
        public string FileId { get; set; }
        public string SharerUserId { get; set; }
        public string RecipientUserId { get; set; }
        public DateTime ShareTimestamp { get; set; }
        public DateTime? Expiration { get; set; }

        public FileShareDto()
        {
            FileId = string.Empty;
            SharerUserId = string.Empty;
            RecipientUserId = string.Empty;
            ShareTimestamp = DateTime.MinValue;
            Expiration = DateTime.MaxValue;
        }
    }
}