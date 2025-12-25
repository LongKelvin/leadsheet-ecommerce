using FileStorageService.Application.DTOs;

using MediatR;

// Query for downloading a file. Returns a FileResponseDto with secure URL.
namespace FileStorageService.Application.Features.Files.Download
{
    public class DownloadFileQuery : IRequest<FileResponseDto>
    {
        public Guid FileId { get; set; }
        public Guid UserId { get; set; }
        public string AuthToken { get; set; } = string.Empty;
    }
}