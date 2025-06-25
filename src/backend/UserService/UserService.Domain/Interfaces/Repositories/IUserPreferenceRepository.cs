using UserService.Domain.Entities;

namespace UserService.Domain.Interfaces.Repositories
{
    public interface IUserPreferenceRepository : IBaseRepository<UserPreference>
    {
        Task<UserPreference?> GetByUserIdAndKeyAsync(Guid userId, string key);

        Task<IEnumerable<UserPreference>> GetByUserIdAsync(Guid userId);

        Task SaveUserPreferencesAsync(Guid userId, IEnumerable<UserPreference> preferences); // Batch update/insert
    }
}