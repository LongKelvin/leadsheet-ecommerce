// Ignore Spelling: Auth

using MediatR;

using Microsoft.AspNetCore.Http;

using UserService.Application.Common.Models;

namespace UserService.Application.Features.Users.Commands
{
    /// <summary>
    /// Command to update user profile image by uploading to FileStorageService.
    /// </summary>
    public record UpdateUserProfileImageCommand : IRequest<Result<string>>
    {
        public Guid UserId { get; init; }
        public IFormFile ImageFile { get; init; } = default!;
        public string AuthToken { get; init; } = string.Empty;
    }
}
