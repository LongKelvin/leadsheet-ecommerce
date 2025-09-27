// Ignore Spelling: Auth

using FileStorageService.Application.DTOs;

using MediatR;

// Query for listing files owned or shared with a user, with optional filters.
namespace FileStorageService.Application.Features.Files.List
{
    public class ListFilesQuery : IRequest<List<FileListItemDto>>
    {
        public Guid UserId { get; set; }
        public string AuthToken { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
    }
}