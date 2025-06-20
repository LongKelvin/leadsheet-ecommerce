using UserService.Domain.Entities;

namespace UserService.Domain.Interfaces.Repositories
{
    public interface IUserConsentRepository : IBaseRepository<UserConsent>
    {
        Task<UserConsent?> GetByUserIdAndConsentTypeAsync(Guid userId, string consentType, string? version = null);

        Task<IEnumerable<UserConsent>> GetByUserIdAsync(Guid userId);

        Task<IEnumerable<UserConsent>> GetActiveConsentsForUserAsync(Guid userId);
    }
}