// Ignore Spelling: Dto

using UserService.Domain.Entities;

namespace UserService.Application.Features.Users.DTOs.Mappers
{
    /// <summary>
    /// Provides static methods for mapping between UserAddress entity and UserAddressDto.
    /// </summary>
    public static class UserAddressMapper
    {
        public static UserAddressDto? ToDto(this UserAddress entity)
        {
            if (entity == null)
                return null;
            return new UserAddressDto
            {
                Id = entity.Id,
                UserId = entity.UserId,
                AddressType = entity.AddressType,
                City = entity.City,
                State = entity.StateOrProvince,
                PostalCode = entity.PostalCode,
                Country = entity.CountryCode,
                IsPrimary = entity.IsPrimary,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.LastUpdatedAt
            };
        }

        // Map from DTO back to entity for updates/creation
        public static UserAddress? ToEntity(this UserAddressDto dto)
        {
            if (dto == null)
                return null;
            return new UserAddress
            {
                Id = dto.Id != Guid.Empty ? dto.Id : Guid.NewGuid(),
                UserId = dto.UserId,
                AddressType = dto.AddressType,
                City = dto.City,
                StateOrProvince = dto.State,
                PostalCode = dto.PostalCode,
                CountryCode = dto.CountryCode,
                Country = dto.Country,
                AdditionalInfo = dto.AdditionalInfo,
                IsPrimary = dto.IsPrimary,
                CreatedAt = dto.CreatedAt,
                LastUpdatedAt = dto.UpdatedAt
            };
        }
    }
}