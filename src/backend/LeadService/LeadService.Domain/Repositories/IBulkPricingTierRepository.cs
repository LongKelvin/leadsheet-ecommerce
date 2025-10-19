using LeadService.Domain.Entities;

namespace LeadService.Domain.Repositories;

/// <summary>
/// Repository interface for bulk pricing tier entities
/// </summary>
public interface IBulkPricingTierRepository
{
    /// <summary>
    /// Add a new bulk pricing tier
    /// </summary>
    Task<BulkPricingTier> AddAsync(BulkPricingTier bulkPricingTier, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get bulk pricing tier by ID
    /// </summary>
    Task<BulkPricingTier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all bulk pricing tiers for a leadsheet
    /// </summary>
    Task<IEnumerable<BulkPricingTier>> GetTiersForLeadSheetAsync(
        Guid leadSheetId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get bulk pricing tiers for a specific leadsheet and currency
    /// </summary>
    Task<IEnumerable<BulkPricingTier>> GetTiersForLeadSheetAndCurrencyAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get active bulk pricing tiers for a leadsheet and currency
    /// </summary>
    Task<IEnumerable<BulkPricingTier>> GetActiveTiersAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get bulk pricing tier by name
    /// </summary>
    Task<BulkPricingTier?> GetByTierNameAsync(
        Guid leadSheetId,
        string tierName, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get bulk pricing tiers that apply to a specific quantity
    /// </summary>
    Task<IEnumerable<BulkPricingTier>> GetTiersForQuantityAsync(
        Guid leadSheetId,
        Guid currencyId,
        int quantity,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the best applicable bulk pricing tier for a quantity
    /// </summary>
    Task<BulkPricingTier?> GetBestTierForQuantityAsync(
        Guid leadSheetId,
        Guid currencyId,
        int quantity,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get bulk pricing tiers ordered by priority
    /// </summary>
    Task<IEnumerable<BulkPricingTier>> GetTiersByPriorityAsync(
        Guid leadSheetId,
        Guid currencyId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get overlapping tiers (tiers with overlapping quantity ranges)
    /// </summary>
    Task<IEnumerable<BulkPricingTier>> GetOverlappingTiersAsync(
        Guid leadSheetId,
        Guid currencyId,
        int minQuantity,
        int? maxQuantity,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get bulk pricing statistics for reporting
    /// </summary>
    Task<BulkPricingStats> GetBulkPricingStatsAsync(
        Guid leadSheetId,
        DateTime fromDate, 
        DateTime toDate, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update an existing bulk pricing tier
    /// </summary>
    Task<BulkPricingTier> UpdateAsync(BulkPricingTier bulkPricingTier, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete a bulk pricing tier
    /// </summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reorder tier priorities
    /// </summary>
    Task ReorderTierPrioritiesAsync(
        Guid leadSheetId,
        Guid currencyId,
        Dictionary<Guid, int> tierPriorities,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Statistics for bulk pricing reporting
/// </summary>
public class BulkPricingStats
{
    public int TotalTiers { get; set; }
    public int ActiveTiers { get; set; }
    public int InactiveTiers { get; set; }
    public decimal TotalDiscountGiven { get; set; }
    public int TotalBulkOrders { get; set; }
    public string? MostUsedTier { get; set; }
    public decimal AverageOrderQuantity { get; set; }
    public decimal AverageDiscountPercentage { get; set; }
    public int LargestSingleOrder { get; set; }
}