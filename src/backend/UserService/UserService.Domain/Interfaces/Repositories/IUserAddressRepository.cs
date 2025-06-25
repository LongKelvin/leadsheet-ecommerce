using UserService.Domain.Entities;
using UserService.Domain.Enums;

namespace UserService.Domain.Interfaces.Repositories
{
    public interface IUserAddressRepository : IBaseRepository<UserAddress>
    {
        Task<IEnumerable<UserAddress>> GetByUserIdAsync(Guid userId);

        Task<UserAddress?> GetPrimaryAddressByUserIdAsync(Guid userId, AddressType addressType);

        Task SetPrimaryAddressAsync(Guid userId, Guid addressId);
    }
}