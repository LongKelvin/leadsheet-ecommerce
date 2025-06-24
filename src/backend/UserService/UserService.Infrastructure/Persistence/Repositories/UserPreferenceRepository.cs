using Microsoft.EntityFrameworkCore;

using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Infrastructure.Persistence.Repositories
{
    public class UserPreferenceRepository(UserDbContext context, IDateTimeProvider dateTimeProvider) : BaseRepository<UserPreference>(context), IUserPreferenceRepository
    {
        private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

        public async Task<UserPreference?> GetByUserIdAndKeyAsync(Guid userId, string key)
        {
            return await _dbSet.FirstOrDefaultAsync(p => p.UserId == userId && p.Key == key);
        }

        public async Task<IEnumerable<UserPreference>> GetByUserIdAsync(Guid userId)
        {
            return await _dbSet.Where(p => p.UserId == userId).ToListAsync();
        }

        public async Task SaveUserPreferencesAsync(Guid userId, IEnumerable<UserPreference> preferences)
        {
            var existingPreferences = await GetByUserIdAsync(userId);
            var preferencesToUpdate = new List<UserPreference>();
            var preferencesToAdd = new List<UserPreference>();

            foreach (var pref in preferences)
            {
                pref.UserId = userId; // Ensure UserId is set
                pref.LastUpdatedAt = _dateTimeProvider.UtcNow;
                var existing = existingPreferences.FirstOrDefault(ep => ep.Key == pref.Key);
                if (existing != null)
                {
                    existing.Value = pref.Value;
                    existing.LastUpdatedAt = pref.LastUpdatedAt;
                    preferencesToUpdate.Add(existing);
                }
                else
                {
                    preferencesToAdd.Add(pref);
                }
            }

            if (preferencesToUpdate.Count != 0)
            {
                UpdateRange(preferencesToUpdate);
            }
            if (preferencesToAdd.Count != 0)
            {
                await AddRangeAsync(preferencesToAdd);
            }
        }
    }
}