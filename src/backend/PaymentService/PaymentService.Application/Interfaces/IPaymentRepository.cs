using PaymentService.Domain.Entities;

namespace PaymentService.Application.Interfaces;

/// <summary>
/// Repository interface for Payment aggregate.
/// Follows repository pattern to abstract data access.
/// </summary>
public interface IPaymentRepository
{
    /// <summary>
    /// Gets a payment by its ID.
    /// </summary>
    Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a payment by order ID.
    /// Business rule: One payment per order.
    /// </summary>
    Task<Payment?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a payment by provider payment ID.
    /// Used for webhook processing and idempotency checks.
    /// </summary>
    Task<Payment?> GetByProviderPaymentIdAsync(string providerPaymentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new payment.
    /// </summary>
    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing payment.
    /// </summary>
    Task UpdateAsync(Payment payment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves all changes to the database.
    /// This triggers domain event dispatching as integration events.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets payments by user ID for history/reporting.
    /// </summary>
    Task<List<Payment>> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins an explicit database transaction for atomic operations.
    /// Used in webhook processing to ensure consistency between database commit and event publishing.
    /// </summary>
    Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
