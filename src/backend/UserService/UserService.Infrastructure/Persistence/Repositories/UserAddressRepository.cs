using Microsoft.EntityFrameworkCore;

using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Enums;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Infrastructure.Persistence.Repositories
{
    public class UserAddressRepository(UserDbContext context, IDateTimeProvider dateTimeProvider) : BaseRepository<UserAddress>(context), IUserAddressRepository
    {
        private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

        public async Task<IEnumerable<UserAddress>> GetByUserIdAsync(Guid userId)
        {
            return await _dbSet.Where(a => a.UserId == userId).ToListAsync();
        }

        public async Task<UserAddress?> GetPrimaryAddressByUserIdAsync(Guid userId, AddressType addressType)
        {
            return await _dbSet
                .FirstOrDefaultAsync(a => a.UserId == userId && a.AddressType == addressType && a.IsPrimary);
        }

        public async Task SetPrimaryAddressAsync(Guid userId, Guid addressId)
        {
            var newPrimaryAddress = await GetByIdAsync(addressId);
            if (newPrimaryAddress == null || newPrimaryAddress.UserId != userId)
            {
                // Handle error: address not found or doesn't belong to user
                throw new InvalidOperationException("Address not found or does not belong to the user.");
            }

            var currentPrimaryAddresses = await _dbSet
                .Where(a => a.UserId == userId && a.AddressType == newPrimaryAddress.AddressType && a.IsPrimary)
                .ToListAsync();

            foreach (var addr in currentPrimaryAddresses)
            {
                if (addr.Id != addressId)
                {
                    addr.IsPrimary = false;
                    addr.LastUpdatedAt = _dateTimeProvider.UtcNow;
                    Update(addr);
                }
            }

            if (!newPrimaryAddress.IsPrimary)
            {
                newPrimaryAddress.IsPrimary = true;
                newPrimaryAddress.LastUpdatedAt = _dateTimeProvider.UtcNow;
                Update(newPrimaryAddress);
            }
            // SaveChangesAsync will be called by the unit of work/handler
        }
    }
}
