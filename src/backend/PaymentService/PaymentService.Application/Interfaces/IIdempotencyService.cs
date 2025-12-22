namespace PaymentService.Application.Interfaces;

/// <summary>
/// Service for managing idempotency keys to prevent duplicate request processing.
/// </summary>
public interface IIdempotencyService
{
    /// <summary>
    /// Checks if an idempotency key has already been processed.
    /// </summary>
    /// <param name="key">The idempotency key to check.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the key exists; otherwise false.</returns>
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a cached response for an idempotency key.
    /// </summary>
    /// <param name="key">The idempotency key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The cached response as a string, or null if not found.</returns>
    Task<string?> GetResponseAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores a response for an idempotency key with expiration.
    /// </summary>
    /// <param name="key">The idempotency key.</param>
    /// <param name="response">The response to cache.</param>
    /// <param name="expiration">Time to live for the cached response.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task SetResponseAsync(string key, string response, TimeSpan expiration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Attempts to acquire a lock for processing an idempotency key.
    /// Prevents concurrent processing of the same request.
    /// </summary>
    /// <param name="key">The idempotency key.</param>
    /// <param name="lockDuration">Duration to hold the lock.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if lock was acquired; false if already locked.</returns>
    Task<bool> TryAcquireLockAsync(string key, TimeSpan lockDuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Releases a lock for an idempotency key.
    /// </summary>
    /// <param name="key">The idempotency key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ReleaseLockAsync(string key, CancellationToken cancellationToken = default);
}
