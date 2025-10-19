using LeadService.Domain.Entities;

namespace LeadService.Domain.Repositories;

/// <summary>
/// Repository interface for price history entities
/// </summary>
public interface IPriceHistoryRepository
{
    /// <summary>
    /// Add a new price history entry
    /// </summary>
    Task<PriceHistory> AddAsync(PriceHistory priceHistory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get price history by ID
    /// </summary>
    Task<PriceHistory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all price history for a leadsheet
    /// </summary>
    Task<IEnumerable<PriceHistory>> GetHistoryForLeadSheetAsync(Guid leadSheetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get price history for a specific leadsheet and currency
    /// </summary>
    Task<IEnumerable<PriceHistory>> GetHistoryForLeadSheetAndCurrencyAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get price history entries that are currently effective
    /// </summary>
    Task<IEnumerable<PriceHistory>> GetCurrentlyEffectiveAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get price history entries for a date range
    /// </summary>
    Task<IEnumerable<PriceHistory>> GetHistoryForDateRangeAsync(
        Guid leadSheetId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get price history entries by change type
    /// </summary>
    Task<IEnumerable<PriceHistory>> GetHistoryByChangeTypeAsync(
        Guid leadSheetId,
        PriceChangeType changeType,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the latest price change for a leadsheet and currency
    /// </summary>
    Task<PriceHistory?> GetLatestPriceChangeAsync(
        Guid leadSheetId,
        Guid currencyId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update an existing price history entry
    /// </summary>
    Task<PriceHistory> UpdateAsync(PriceHistory priceHistory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete a price history entry
    /// </summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}