// Ignore Spelling: Metadata dto Dtos

using FileStorageService.Application.Common.Models;

// Manual mapping methods for converting between DTOs and domain models/entities.
namespace FileStorageService.Application.DTOs.Mappers
{
    public static class FileMapper
    {
        // Map FileUploadDto to FileMetadataModel
        public static FileMetadataModel ToMetadataModel(FileUploadDto dto, string userId, string leadSheetId)
        {
            return new FileMetadataModel
            {
                FileId = string.Empty, // to be set after upload
                UserId = userId,
                LeadSheetId = leadSheetId,
                Name = dto.Name,
                ContentType = dto.ContentType,
                Size = dto.Size,
                CreatedAt = DateTime.UtcNow,
                SharedWith = []
            };
        }

        // Map FileUploadDto to FileMetadataModel (with path)
        public static FileMetadataModel ToMetadataModel(FileUploadDto dto, string userId, string leadSheetId, string path = "")
        {
            return new FileMetadataModel
            {
                FileId = string.Empty, // to be set after upload
                UserId = userId,
                LeadSheetId = leadSheetId,
                Name = dto.Name,
                ContentType = dto.ContentType,
                Size = dto.Size,
                CreatedAt = DateTime.UtcNow,
                SharedWith = [],
                Path = path
            };
        }

        // Map FileMetadataModel to FileResponseDto
        public static FileResponseDto ToFileResponseDto(FileMetadataModel model, string? url = "")
        {
            return new FileResponseDto
            {
                FileId = model.FileId,
                Name = model.Name,
                ContentType = model.ContentType,
                Size = model.Size,
                CreatedAt = model.CreatedAt,
                Url = url!
            };
        }

        // Map FileMetadataModel to FileListItemDto
        public static FileListItemDto ToFileListItemDto(FileMetadataModel model)
        {
            return new FileListItemDto
            {
                FileId = model.FileId,
                Name = model.Name,
                ContentType = model.ContentType,
                Size = model.Size,
                CreatedAt = model.CreatedAt
            };
        }

        // Map list of FileMetadataModel to list of FileListItemDto
        public static List<FileListItemDto> ToFileListItemDtos(List<FileMetadataModel> models)
        {
            return [.. models.Select(ToFileListItemDto)];
        }

        // Map FileMetadataModel to FileMetadataDto (detailed info)
        public static FileMetadataDto ToFileMetadataDto(FileMetadataModel model)
        {
            return new FileMetadataDto
            {
                FileId = model.FileId,
                UserId = model.UserId,
                LeadSheetId = model.LeadSheetId,
                Name = model.Name,
                ContentType = model.ContentType,
                Size = model.Size,
                CreatedAt = model.CreatedAt,
                SharedWith = model.SharedWith?.Select(u => new FileShareDto
                {
                    FileId = model.FileId,
                    SharerUserId = model.UserId, // assuming owner is sharer
                    RecipientUserId = u,
                    ShareTimestamp = model.CreatedAt // or use actual share time-stamp if available
                }).ToList() ?? []
            };
        }

        // Map FileMetadataModel to FileMetadata (domain entity)
        public static FileStorageService.Domain.Entities.FileMetadata ToDomainEntity(FileMetadataModel model)
        {
            var fileId = Guid.TryParse(model.FileId, out var fid) ? fid : Guid.Empty;
            var userId = Guid.TryParse(model.UserId, out var uid) ? uid : Guid.Empty;
            Guid? leadSheetId = null;
            if (!string.IsNullOrEmpty(model.LeadSheetId) && Guid.TryParse(model.LeadSheetId, out var lid))
                leadSheetId = lid;
            return new FileStorageService.Domain.Entities.FileMetadata(
                fileId,
                userId,
                leadSheetId,
                new List<string>(), // Tags, adjust as needed
                new List<Guid>(), // SharedUserIds, adjust as needed
                new List<FileStorageService.Domain.Entities.FilePermission>(), // Permissions, adjust as needed
                model.CreatedAt,
                model.Path
            );
        }

        // Map FileMetadata (domain entity) to FileMetadataModel
        public static FileMetadataModel ToModel(FileStorageService.Domain.Entities.FileMetadata entity)
        {
            return new FileMetadataModel
            {
                FileId = entity.FileId.ToString(),
                UserId = entity.OwnerId.ToString(),
                LeadSheetId = entity.LeadSheetId?.ToString() ?? string.Empty,
                Name = entity.Name,
                ContentType = entity.ContentType,
                Size = entity.Size,
                CreatedAt = entity.CreatedAt,
                SharedWith = entity.SharedUserIds.Select(id => id.ToString()).ToList(),
                Path = entity.Path
            };
        }
    }
}