using Microsoft.EntityFrameworkCore;

using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Infrastructure.Persistence.Repositories
{
    public class UserProfileRepository(UserDbContext userDbContext) :
        BaseRepository<UserProfile>(userDbContext), IUserProfileRepository
    {
        public async Task<bool> ExistsByUserIdAsync(Guid userId)
        {
            return await _context.UserProfiles
            .AsNoTracking()
                .AnyAsync(p => p.UserId == userId);
        }

        public async Task<UserProfile?> GetByUserIdAsync(Guid userId)
        {
            return await _dbSet.FindAsync(userId);
        }
    }
}