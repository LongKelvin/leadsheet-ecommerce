// Ignore Spelling: Auth

using MediatR;

// Command for deleting a file. Only owner/admin can delete.
namespace FileStorageService.Application.Features.Files.Delete
{
    public class DeleteFileCommand : IRequest<bool>
    {
        public Guid FileId { get; set; }
        public Guid UserId { get; set; }
        public string AuthToken { get; set; } = string.Empty;
    }
}