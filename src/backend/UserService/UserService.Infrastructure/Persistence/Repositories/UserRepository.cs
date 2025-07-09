// Ignore Spelling: Usernames

using System.Linq.Expressions;
using System.Security.Claims;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Sprache;

using UserService.Application.Common.Models;
using UserService.Application.Common.Models.Paginates;
using UserService.Domain.Entities;
using UserService.Domain.Enums;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Infrastructure.Persistence.Repositories
{
    public class UserRepository(UserDbContext context, UserManager<ApplicationUser> _userManager) : BaseRepository<ApplicationUser>(context), IUserRepository
    {
        public async Task<ApplicationUser?> GetByEmailAsync(string email)
        {
            return await _dbSet.FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<ApplicationUser?> GetByNormalizedEmailAsync(string normalizedEmail)
        {
            return await _dbSet.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);
        }

        public async Task<ApplicationUser?> GetByUsernameAsync(string username)
        {
            return await _dbSet.FirstOrDefaultAsync(u => u.UserName == username);
        }

        public async Task<ApplicationUser?> GetByNormalizedUsernameAsync(string normalizedUsername)
        {
            return await _dbSet.FirstOrDefaultAsync(u => u.NormalizedUserName == normalizedUsername);
        }

        public async Task<ApplicationUser?> GetByPhoneNumberAsync(string phoneNumber)
        {
            return await _dbSet.FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber);
        }

        public async Task<IEnumerable<ApplicationUser>> GetUsersByRoleAsync(Guid roleId)
        {
            var usersByRoles = await _context.Users
                .Where(user => _context.UserRoles.Any(ur => ur.UserId == user.Id
                && ur.RoleId == roleId))
                .ToListAsync();

            return usersByRoles;
        }

        public async Task<IEnumerable<ApplicationUser>> GetUsersByUserTypeAsync(UserType userType)
        {
            return await _dbSet.Where(u => u.UserType == userType).ToListAsync();
        }

        public async Task<IEnumerable<ApplicationUser>> GetActiveUsersAsync()
        {
            return await _dbSet.Where(u => u.IsActive).ToListAsync();
        }

        public async Task<IEnumerable<ApplicationUser>> GetInactiveUsersAsync()
        {
            return await _dbSet.Where(u => !u.IsActive).ToListAsync();
        }

        public async Task<IEnumerable<string>> GetUsernamesBySearchTermAsync(string searchTerm, int take = 10)
        {
            return await _dbSet
                .Where(u => u.UserName != null && u.UserName.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase))
                .Select(u => u.UserName!) // UserName is null-able in IdentityUser
                .Take(take)
                .ToListAsync();
        }

        public async Task<bool> IsEmailConfirmedAsync(Guid userId)
        {
            var user = await GetByIdAsync(userId);
            return user?.EmailConfirmed ?? false;
        }

        public async Task<string?> GetUserFullNameAsync(Guid userId)
        {
            var user = await GetByIdAsync(userId);
            return user?.GetFullName(); // Assuming GetFullName() is a method on ApplicationUser
        }

        public async Task<PaginatedList<ApplicationUser>> GetPaginatedUsersAsync(GetPaginatedUsersRequest request)
        {
            var query = _dbSet.AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var searchTermLower = request.SearchTerm.ToLower();
                query = query.Where(u =>
                    (u.FirstName != null && u.FirstName.Contains(searchTermLower, StringComparison.CurrentCultureIgnoreCase)) ||
                    (u.LastName != null && u.LastName.Contains(searchTermLower, StringComparison.CurrentCultureIgnoreCase)) ||
                    (u.Email != null && u.Email.Contains(searchTermLower, StringComparison.CurrentCultureIgnoreCase)) ||
                    (u.UserName != null && u.UserName.Contains(searchTermLower, StringComparison.CurrentCultureIgnoreCase)));
            }

            if (request.UserType.HasValue)
            {
                query = query.Where(u => u.UserType == request.UserType.Value);
            }

            if (request.IsActive.HasValue)
            {
                query = query.Where(u => u.IsActive == request.IsActive.Value);
            }

            // Sorting
            if (!string.IsNullOrWhiteSpace(request.SortBy))
            {
                // This requires more complex logic for dynamic sorting by property name
                // For simplicity, let's sort by CreatedAt or UserName as examples
                if (request.SortBy.Equals("CreatedAt", StringComparison.OrdinalIgnoreCase))
                {
                    query = request.SortAscending ? query.OrderBy(u => u.CreatedAt) : query.OrderByDescending(u => u.CreatedAt);
                }
                else if (request.SortBy.Equals("UserName", StringComparison.OrdinalIgnoreCase))
                {
                    query = request.SortAscending ? query.OrderBy(u => u.UserName) : query.OrderByDescending(u => u.UserName);
                }
            }
            else
            {
                query = query.OrderByDescending(u => u.CreatedAt); // Default sort
            }

            var totalCount = await query.CountAsync();
            var users = await query
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync();

            return new PaginatedList<ApplicationUser>(users, totalCount, request.PageNumber, request.PageSize);
        }

        public async Task<ApplicationUser?> GetUserByIdAsync(Guid userId, params Expression<Func<ApplicationUser, object>>[] includes)
        {
            IQueryable<ApplicationUser> query = _context.Users;

            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            return await query.FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task<ApplicationUser?> GetOrCreateUserFromExternalLoginAsync(ExternalLoginInfo info)
        {
            var user = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
            if (user != null)
                return user;

            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrEmpty(email))
                return null;

            var firstName = info.Principal.FindFirstValue(ClaimTypes.GivenName);
            var lastName = info.Principal.FindFirstValue(ClaimTypes.Surname);
            var fullName = info.Principal.FindFirstValue(ClaimTypes.Name);

            user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = firstName ?? string.Empty,
                    LastName = lastName ?? string.Empty,
                    DisplayName = fullName ?? email
                };

                user.Activate();

                var created = await _userManager.CreateAsync(user);
                if (!created.Succeeded)
                    return null;
            }

            var linked = await _userManager.AddLoginAsync(user, info);
            return linked.Succeeded ? user : null;
        }

        public async Task<bool> TryLinkExternalLoginAsync(ApplicationUser user, ExternalLoginInfo info)
        {
            var result = await _userManager.AddLoginAsync(user, info);
            return result.Succeeded;
        }
    }
}