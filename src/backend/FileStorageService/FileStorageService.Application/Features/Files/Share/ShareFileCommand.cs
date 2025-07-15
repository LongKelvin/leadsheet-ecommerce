// Ignore Spelling: Auth

using MediatR;

// Command for sharing a file with another user.
namespace FileStorageService.Application.Features.Files.Share
{
    public class ShareFileCommand : IRequest<bool>
    {
        public Guid FileId { get; set; }
        public Guid SharerUserId { get; set; }
        public Guid RecipientUserId { get; set; }
        public string AuthToken { get; set; } = string.Empty;
        public DateTime? Expiration { get; set; }
    }
}