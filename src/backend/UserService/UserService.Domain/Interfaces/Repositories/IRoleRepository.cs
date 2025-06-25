using UserService.Domain.Enums;

namespace UserService.Domain.Interfaces.Repositories
{
    public interface IRoleRepository : IBaseRepository<ApplicationRole>
    {
        Task<ApplicationRole?> GetByNameAsync(string roleName);

        Task<ApplicationRole?> GetByNormalizedNameAsync(string normalizedRoleName);

        Task<IEnumerable<ApplicationRole>> GetUserRolesAsync(Guid userId);

        Task<IEnumerable<ApplicationRole>> GetSystemRolesAsync();

        Task<IEnumerable<ApplicationRole>> GetActiveRolesAsync();

        Task<bool> RoleExistsAsync(string roleName);

        Task AddUserToRoleAsync(Guid userId, Guid roleId, Guid? assignedByUserId);

        Task RemoveUserFromRoleAsync(Guid userId, Guid roleId);

        Task<bool> IsUserInRoleAsync(Guid userId, string roleName);
    }
}