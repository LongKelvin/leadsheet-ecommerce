using Microsoft.EntityFrameworkCore;

using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Enums;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Infrastructure.Persistence.Repositories
{
    public class RoleRepository(UserDbContext context, IDateTimeProvider dateTimeProvider) : BaseRepository<ApplicationRole>(context), IRoleRepository
    {
        private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider; // For AssignedAt

        public async Task<ApplicationRole?> GetByNameAsync(string roleName)
        {
            return await _dbSet.FirstOrDefaultAsync(r => r.Name == roleName);
        }

        public async Task<ApplicationRole?> GetByNormalizedNameAsync(string normalizedRoleName)
        {
            return await _dbSet.FirstOrDefaultAsync(r => r.NormalizedName == normalizedRoleName);
        }

        public async Task<IEnumerable<ApplicationRole>> GetUserRolesAsync(Guid userId)
        {
            var rolesByUser = await _context.Roles
                .Where(role => _context.UserRoles.Any(ur => ur.RoleId == role.Id && ur.UserId == userId))
                .ToListAsync();

            return rolesByUser;
        }

        public async Task<IEnumerable<ApplicationRole>> GetSystemRolesAsync()
        {
            return await _dbSet.Where(r => r.IsSystemRole).ToListAsync();
        }

        public async Task<IEnumerable<ApplicationRole>> GetActiveRolesAsync()
        {
            return await _dbSet.Where(r => r.IsActive).ToListAsync();
        }

        public async Task<bool> RoleExistsAsync(string roleName)
        {
            return await _dbSet.AnyAsync(r => r.Name == roleName);
        }

        public async Task AddUserToRoleAsync(Guid userId, Guid roleId, Guid? assignedByUserId)
        {
            var userRole = new UserRole
            {
                UserId = userId,
                RoleId = roleId,
                AssignedAt = _dateTimeProvider.UtcNow, // Use IDateTimeProvider
                AssignedByUserId = assignedByUserId
            };
            await _context.UserRoles.AddAsync(userRole);
        }

        public async Task RemoveUserFromRoleAsync(Guid userId, Guid roleId)
        {
            var userRole = await _context.UserRoles
                .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == roleId);
            if (userRole != null)
            {
                _context.UserRoles.Remove(userRole);
            }
        }

        public async Task<bool> IsUserInRoleAsync(Guid userId, string roleName)
        {
            var role = await GetByNameAsync(roleName);
            if (role == null)
                return false;

            return await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == role.Id);
        }
    }
}