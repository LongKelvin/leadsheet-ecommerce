// Ignore Spelling: metadata

using FileStorageService.Application.DTOs;
using FileStorageService.Application.Interfaces;
using FileStorageService.Domain.Exceptions;
using FileStorageService.Domain.Interfaces;

using MediatR;

/// <summary>
/// Handles listing files for a user, supports filters.
/// </summary>
namespace FileStorageService.Application.Features.Files.List
{
    public class ListFilesHandler(
        IMetadataRepository metadataRepository,
        IUserServiceClient userServiceClient) : IRequestHandler<ListFilesQuery, List<FileListItemDto>>
    {
        private readonly IMetadataRepository _metadataRepository = metadataRepository;
        private readonly IUserServiceClient _userServiceClient = userServiceClient;

        public async Task<List<FileListItemDto>> Handle(ListFilesQuery request, CancellationToken cancellationToken)
        {
            // Validate user
            var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId.ToString(), request.AuthToken);
            if (!isAuthorized)
                throw new AccessDeniedException();

            // Retrieve files owned or shared with user
            var files = await _metadataRepository.GetFilesForUserAsync(request.UserId, cancellationToken);
            if (!string.IsNullOrEmpty(request.FileType))
                files = [.. files.Where(f => f.ContentType == request.FileType)];


            // Use FileManualMapper.ToFileListItemDtos for mapping list of metadata to DTOs.
            return [.. files.Select(f => new FileListItemDto
            {
                FileId = f.FileId.ToString(),
                Name = f.Name,
                ContentType = f.ContentType,
                Size = f.Size,
                CreatedAt = f.CreatedAt
            })];
        }
    }
}
