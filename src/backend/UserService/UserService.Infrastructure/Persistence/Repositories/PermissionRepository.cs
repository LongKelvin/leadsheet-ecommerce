using Microsoft.EntityFrameworkCore;

using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Infrastructure.Persistence.Repositories
{
    public class PermissionRepository(UserDbContext context, IDateTimeProvider dateTimeProvider) : BaseRepository<Permission>(context), IPermissionRepository
    {
        private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

        public async Task<Permission?> GetByNameAsync(string permissionName)
        {
            return await _dbSet.FirstOrDefaultAsync(p => p.Name == permissionName);
        }

        public async Task<IEnumerable<Permission>> GetPermissionsByCategoryAsync(string category)
        {
            return await _dbSet.Where(p => p.Category == category).ToListAsync();
        }

        public async Task<IEnumerable<Permission>> GetPermissionsByResourceAsync(string resource)
        {
            return await _dbSet.Where(p => p.Resource == resource).ToListAsync();
        }

        public async Task<IEnumerable<Permission>> GetPermissionsByRoleAsync(Guid roleId)
        {
            return await _context.RolePermissions
                .Where(rp => rp.RoleId == roleId)
                .Select(rp => rp.Permission)
                .Distinct()
                .ToListAsync();
        }

        public async Task<IEnumerable<Permission>> GetUserEffectivePermissionsAsync(Guid userId)
        {
            // Permissions from roles
            var rolePermissions = await _context.UserRoles
                .Where(ur => ur.UserId == userId)
                .SelectMany(ur => ur.Role.RolePermissions.Select(rp => rp.Permission))
                .ToListAsync();

            // Direct permissions (if UserPermissionAssignment entity and DbSet exist)
            var directPermissions = new List<Permission>();
            if (_context.UserPermissionAssignments != null) // Check if DbSet exists
            {
                directPermissions = await _context.UserPermissionAssignments
                   .Where(upa => upa.UserId == userId)
                   .Select(upa => upa.Permission)
                   .ToListAsync();
            }

            return rolePermissions.Union(directPermissions).Distinct().ToList();
        }

        public async Task AddPermissionToRoleAsync(Guid permissionId, Guid roleId)
        {
            var rolePermission = new RolePermission
            {
                PermissionId = permissionId,
                RoleId = roleId,
                AssignedAt = _dateTimeProvider.UtcNow
            };
            // Check if it already exists to prevent duplicates if DB constraint isn't enough
            bool exists = await _context.RolePermissions
                .AnyAsync(rp => rp.RoleId == roleId && rp.PermissionId == permissionId);
            if (!exists)
            {
                await _context.RolePermissions.AddAsync(rolePermission);
            }
        }

        public async Task RemovePermissionFromRoleAsync(Guid permissionId, Guid roleId)
        {
            var rolePermission = await _context.RolePermissions
                .FirstOrDefaultAsync(rp => rp.PermissionId == permissionId && rp.RoleId == roleId);
            if (rolePermission != null)
            {
                _context.RolePermissions.Remove(rolePermission);
            }
        }

        public async Task AssignDirectPermissionToUserAsync(Guid permissionId, Guid userId, Guid? assignedByUserId)
        {
            if (_context.UserPermissionAssignments == null)
                throw new InvalidOperationException("UserPermissionAssignments DbSet is not configured.");

            var userPermission = new UserPermissionAssignment
            {
                PermissionId = permissionId,
                UserId = userId,
                AssignedAt = _dateTimeProvider.UtcNow,
                AssignedByUserId = assignedByUserId
            };
            bool exists = await _context.UserPermissionAssignments
                .AnyAsync(upa => upa.UserId == userId && upa.PermissionId == permissionId);
            if (!exists)
            {
                await _context.UserPermissionAssignments.AddAsync(userPermission);
            }
        }

        public async Task RemoveDirectPermissionFromUserAsync(Guid permissionId, Guid userId)
        {
            if (_context.UserPermissionAssignments == null)
                throw new InvalidOperationException("UserPermissionAssignments DbSet is not configured.");

            var userPermission = await _context.UserPermissionAssignments
                .FirstOrDefaultAsync(upa => upa.PermissionId == permissionId && upa.UserId == userId);
            if (userPermission != null)
            {
                _context.UserPermissionAssignments.Remove(userPermission);
            }
        }
    }
}
