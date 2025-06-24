using Microsoft.EntityFrameworkCore;

using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Infrastructure.Persistence.Repositories
{
    public class UserConsentRepository(UserDbContext context) : BaseRepository<UserConsent>(context), IUserConsentRepository
    {
        public async Task<UserConsent?> GetByUserIdAndConsentTypeAsync(Guid userId, string consentType, string? version = null)
        {
            var query = _dbSet.Where(c => c.UserId == userId && c.ConsentType == consentType);
            if (!string.IsNullOrWhiteSpace(version))
            {
                query = query.Where(c => c.Version == version);
            }
            return await query.FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<UserConsent>> GetByUserIdAsync(Guid userId)
        {
            return await _dbSet.Where(c => c.UserId == userId).ToListAsync();
        }

        public async Task<IEnumerable<UserConsent>> GetActiveConsentsForUserAsync(Guid userId)
        {
            return await _dbSet.Where(c => c.UserId == userId && c.IsGiven).ToListAsync();
        }
    }
}
