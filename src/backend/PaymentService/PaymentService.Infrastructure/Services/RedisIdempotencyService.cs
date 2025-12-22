using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using PaymentService.Application.Interfaces;

namespace PaymentService.Infrastructure.Services;

/// <summary>
/// Redis-backed idempotency service for duplicate request prevention.
/// </summary>
public sealed class RedisIdempotencyService : IIdempotencyService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisIdempotencyService> _logger;
    private const string ResponseKeyPrefix = "idempotency:response:";
    private const string LockKeyPrefix = "idempotency:lock:";

    public RedisIdempotencyService(
        IDistributedCache cache,
        ILogger<RedisIdempotencyService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        var responseKey = GetResponseKey(key);
        var cachedResponse = await _cache.GetStringAsync(responseKey, cancellationToken);
        return cachedResponse is not null;
    }

    public async Task<string?> GetResponseAsync(string key, CancellationToken cancellationToken = default)
    {
        var responseKey = GetResponseKey(key);
        var cachedResponse = await _cache.GetStringAsync(responseKey, cancellationToken);

        if (cachedResponse is not null)
        {
            _logger.LogInformation("Idempotency key {Key} found in cache, returning cached response", key);
        }

        return cachedResponse;
    }

    public async Task SetResponseAsync(
        string key,
        string response,
        TimeSpan expiration,
        CancellationToken cancellationToken = default)
    {
        var responseKey = GetResponseKey(key);
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration
        };

        await _cache.SetStringAsync(responseKey, response, options, cancellationToken);

        _logger.LogInformation(
            "Stored response for idempotency key {Key} with expiration {Expiration}",
            key,
            expiration);
    }

    public async Task<bool> TryAcquireLockAsync(
        string key,
        TimeSpan lockDuration,
        CancellationToken cancellationToken = default)
    {
        var lockKey = GetLockKey(key);

        try
        {
            var existingLock = await _cache.GetStringAsync(lockKey, cancellationToken);
            if (existingLock is not null)
            {
                _logger.LogWarning("Lock already exists for idempotency key {Key}", key);
                return false;
            }

            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = lockDuration
            };

            await _cache.SetStringAsync(lockKey, DateTime.UtcNow.ToString("O"), options, cancellationToken);

            _logger.LogInformation("Acquired lock for idempotency key {Key}", key);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to acquire lock for idempotency key {Key}", key);
            return false;
        }
    }

    public async Task ReleaseLockAsync(string key, CancellationToken cancellationToken = default)
    {
        var lockKey = GetLockKey(key);

        try
        {
            await _cache.RemoveAsync(lockKey, cancellationToken);
            _logger.LogInformation("Released lock for idempotency key {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to release lock for idempotency key {Key}", key);
        }
    }

    private static string GetResponseKey(string key) => $"{ResponseKeyPrefix}{key}";
    private static string GetLockKey(string key) => $"{LockKeyPrefix}{key}";
}
