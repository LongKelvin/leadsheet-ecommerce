// Ignore Spelling: Dto

using UserService.Domain.Entities;

namespace UserService.Application.Features.Users.DTOs.Mappers
{
    /// <summary>
    /// Provides static methods for mapping between UserPreference entity and UserPreferenceDto.
    /// </summary>
    public static class UserPreferenceMapper
    {
        public static UserPreferenceDto? ToDto(this UserPreference entity)
        {
            if (entity == null)
                return null;
            return new UserPreferenceDto
            {
                Id = entity.Id,
                UserId = entity.UserId,
                Key = entity.Key,
                Value = entity.Value,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.LastUpdatedAt
            };
        }

        // Optional: Method to map from DTO back to entity for updates/creation
        public static UserPreference? ToEntity(this UserPreferenceDto dto)
        {
            if (dto == null)
                return null;
            return new UserPreference
            {
                Id = dto.Id != Guid.Empty ? dto.Id : Guid.NewGuid(),
                UserId = dto.UserId,
                Key = dto.Key,
                Value = dto.Value,
                CreatedAt = dto.CreatedAt,
                LastUpdatedAt = dto.UpdatedAt
            };
        }
    }
}