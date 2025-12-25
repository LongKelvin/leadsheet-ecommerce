using Microsoft.EntityFrameworkCore.Storage;
using PaymentService.Application.Interfaces;

namespace PaymentService.Infrastructure.Data;

/// <summary>
/// Adapter that wraps EF Core's IDbContextTransaction to implement ITransaction interface.
/// This allows the Application layer to remain independent of EF Core.
/// </summary>
internal sealed class EfCoreTransactionAdapter : ITransaction
{
    private readonly IDbContextTransaction _transaction;

    public EfCoreTransactionAdapter(IDbContextTransaction transaction)
    {
        _transaction = transaction ?? throw new ArgumentNullException(nameof(transaction));
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        return _transaction.CommitAsync(cancellationToken);
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        return _transaction.RollbackAsync(cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        return _transaction.DisposeAsync();
    }
}
