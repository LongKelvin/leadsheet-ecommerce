using UserService.Domain.Entities;

namespace UserService.Domain.Interfaces.Repositories
{
    public interface IPermissionRepository : IBaseRepository<Permission>
    {
        Task<Permission?> GetByNameAsync(string permissionName);

        Task<IEnumerable<Permission>> GetPermissionsByCategoryAsync(string category);

        Task<IEnumerable<Permission>> GetPermissionsByResourceAsync(string resource);

        Task<IEnumerable<Permission>> GetPermissionsByRoleAsync(Guid roleId);

        // To get all permissions a user has (directly and via roles)
        Task<IEnumerable<Permission>> GetUserEffectivePermissionsAsync(Guid userId);

        Task AddPermissionToRoleAsync(Guid permissionId, Guid roleId);

        Task RemovePermissionFromRoleAsync(Guid permissionId, Guid roleId);

        // If direct user permissions are allowed
        Task AssignDirectPermissionToUserAsync(Guid permissionId, Guid userId, Guid? assignedByUserId);

        Task RemoveDirectPermissionFromUserAsync(Guid permissionId, Guid userId);
    }
}