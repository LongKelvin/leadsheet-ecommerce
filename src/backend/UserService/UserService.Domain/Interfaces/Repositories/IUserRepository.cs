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

        // Paginated results
        Task<(IEnumerable<ApplicationUser> Users, int TotalCount)> GetPaginatedUsersAsync(
            int pageNumber,
            int pageSize,
            string? searchTerm = null,
            UserType? userType = null,
            bool? isActive = null,
            string? sortBy = null,
            bool sortAscending = true);
    }
}