using MediatR;

// Query for streaming a file directly. Returns a file stream for direct download.
namespace FileStorageService.Application.Features.Files.Download
{
    public class DownloadFileStreamQuery : IRequest<FileStreamResult?>
    {
        public Guid FileId { get; set; }
        public Guid UserId { get; set; }
        public string AuthToken { get; set; } = string.Empty;
    }

    public class FileStreamResult
    {
        public Stream Stream { get; set; } = null!;
        public string ContentType { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
    }
}
