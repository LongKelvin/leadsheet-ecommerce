using LeadService.Domain.Entities;

namespace LeadService.Domain.Repositories;

/// <summary>
/// Repository interface for Currency entity operations
/// </summary>
public interface ICurrencyRepository
{
    /// <summary>
    /// Get currency by ISO code (e.g., "USD", "VND")
    /// </summary>
    Task<Currency?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get currency by ID
    /// </summary>
    Task<Currency?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all active currencies ordered by display order
    /// </summary>
    Task<IEnumerable<Currency>> GetActiveCurrenciesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all currencies (active and inactive)
    /// </summary>
    Task<IEnumerable<Currency>> GetAllCurrenciesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if currency exists by code
    /// </summary>
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Add new currency
    /// </summary>
    Task AddAsync(Currency currency, CancellationToken cancellationToken = default);

    /// <summary>
    /// Update existing currency
    /// </summary>
    Task UpdateAsync(Currency currency, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete currency (if no pricing references exist)
    /// </summary>
    Task DeleteAsync(Currency currency, CancellationToken cancellationToken = default);
}