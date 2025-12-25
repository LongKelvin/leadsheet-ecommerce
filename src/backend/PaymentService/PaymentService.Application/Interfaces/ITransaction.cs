namespace PaymentService.Application.Interfaces;

/// <summary>
/// Represents a database transaction with commit and rollback capabilities.
/// Abstraction to avoid EF Core dependencies in the Application layer.
/// </summary>
public interface ITransaction : IAsyncDisposable
{
    /// <summary>
    /// Commits the transaction, persisting all changes to the database.
    /// </summary>
    Task CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rolls back the transaction, discarding all changes.
    /// </summary>
    Task RollbackAsync(CancellationToken cancellationToken = default);
}
