using System.Linq.Expressions;

using Microsoft.AspNetCore.Identity;

using UserService.Domain.Entities;
using UserService.Domain.Enums;

namespace UserService.Domain.Interfaces.Repositories
{
    public interface IUserRepository : IBaseRepository<ApplicationUser>
    {
        Task<ApplicationUser?> GetByEmailAsync(string email);

        Task<ApplicationUser?> GetByNormalizedEmailAsync(string normalizedEmail);

        Task<ApplicationUser?> GetByUsernameAsync(string username);

        Task<ApplicationUser?> GetByNormalizedUsernameAsync(string normalizedUsername);

        Task<ApplicationUser?> GetByPhoneNumberAsync(string phoneNumber);

        Task<IEnumerable<ApplicationUser>> GetUsersByRoleAsync(Guid roleId); // Or by role name

        Task<IEnumerable<ApplicationUser>> GetUsersByUserTypeAsync(UserType userType);

        Task<IEnumerable<ApplicationUser>> GetActiveUsersAsync();

        Task<IEnumerable<ApplicationUser>> GetInactiveUsersAsync();

        Task<IEnumerable<string>> GetUsernamesBySearchTermAsync(string searchTerm, int take = 10);

        // More specific methods
        Task<bool> IsEmailConfirmedAsync(Guid userId);

        Task<string?> GetUserFullNameAsync(Guid userId);

        Task<ApplicationUser?> GetUserByIdAsync(Guid userId, params Expression<Func<ApplicationUser, object>>[] includes);

        // External user operation
        Task<ApplicationUser?> GetOrCreateUserFromExternalLoginAsync(ExternalLoginInfo info);
        Task<bool> TryLinkExternalLoginAsync(ApplicationUser user, ExternalLoginInfo info);

        Task<int> SaveChangesAsync();
    }
}