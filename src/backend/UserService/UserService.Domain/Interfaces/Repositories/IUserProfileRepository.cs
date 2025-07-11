using UserService.Domain.Entities;

namespace UserService.Domain.Interfaces.Repositories
{
    public interface IUserProfileRepository : IBaseRepository<UserProfile>
    {
        /// <summary>
        /// Get a user profile by the owning user ID.
        /// </summary>
        Task<UserProfile?> GetByUserIdAsync(Guid userId);

        /// <summary>
        /// Check if profile exists for a given user.
        /// </summary>
        Task<bool> ExistsByUserIdAsync(Guid userId);
    }
}
