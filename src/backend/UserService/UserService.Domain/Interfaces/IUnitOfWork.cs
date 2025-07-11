using UserService.Domain.Interfaces.Repositories;

namespace UserService.Domain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IUserRepository Users { get; }

        IUserProfileRepository UserProfiles { get; }

        // Save changes (transactional unit)
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        Task BeginTransactionAsync();

        Task CommitTransactionAsync();

        Task RollbackTransactionAsync();
    }
}