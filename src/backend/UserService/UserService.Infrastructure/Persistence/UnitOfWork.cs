using Microsoft.EntityFrameworkCore.Storage;

using UserService.Domain.Interfaces;
using UserService.Domain.Interfaces.Repositories;

namespace UserService.Infrastructure.Persistence
{
    public class UnitOfWork(
        UserDbContext context,
        IUserRepository userRepository,
        IUserProfileRepository userProfileRepository) : IUnitOfWork
    {
        private readonly UserDbContext _context = context ?? throw new ArgumentNullException(nameof(context));
        private IDbContextTransaction? _currentTransaction;

        public IUserRepository Users { get; } = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        public IUserProfileRepository UserProfiles { get; } = userProfileRepository ?? throw new ArgumentNullException(nameof(userProfileRepository));

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }

        // Transaction Handling
        public async Task BeginTransactionAsync()
        {
            _currentTransaction ??= await _context.Database.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
                if (_currentTransaction != null)
                {
                    await _currentTransaction.CommitAsync();
                }
            }
            catch
            {
                await RollbackTransactionAsync();
                throw;
            }
            finally
            {
                if (_currentTransaction != null)
                {
                    await _currentTransaction.DisposeAsync();
                    _currentTransaction = null;
                }
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.RollbackAsync();
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                _context?.Dispose();
                _currentTransaction?.Dispose();
            }
        }
    }
}