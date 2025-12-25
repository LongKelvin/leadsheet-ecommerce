using LeadService.Domain.Entities;

namespace LeadService.Domain.Repositories;

/// <summary>
/// Repository interface for LeadSheetPricing entity operations
/// Handles pricing CRUD, discount queries, and currency-based filtering
/// </summary>
public interface ILeadSheetPricingRepository
{
    /// <summary>
    /// Get pricing by ID with currency information
    /// </summary>
    Task<LeadSheetPricing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get current active pricing for a leadsheet
    /// </summary>
    Task<LeadSheetPricing?> GetCurrentPricingAsync(Guid leadSheetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all pricing for a leadsheet (including historical)
    /// </summary>
    Task<IEnumerable<LeadSheetPricing>> GetByLeadSheetIdAsync(Guid leadSheetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get active pricing for a leadsheet
    /// </summary>
    Task<LeadSheetPricing?> GetActiveByLeadSheetIdAsync(Guid leadSheetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all active pricing entries
    /// </summary>
    Task<IEnumerable<LeadSheetPricing>> GetActivePricingAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get pricing with active discounts
    /// </summary>
    Task<IEnumerable<LeadSheetPricing>> GetDiscountedPricingAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get pricing by currency
    /// </summary>
    Task<IEnumerable<LeadSheetPricing>> GetByCurrencyAsync(Guid currencyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get pricing in price range
    /// </summary>
    Task<IEnumerable<LeadSheetPricing>> GetByPriceRangeAsync(decimal minPrice, decimal maxPrice, Guid? currencyId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get pricing with discounts expiring within specified days
    /// </summary>
    Task<IEnumerable<LeadSheetPricing>> GetExpiringDiscountsAsync(int withinDays, CancellationToken cancellationToken = default);

    /// <summary>
    /// Add new pricing
    /// </summary>
    Task AddAsync(LeadSheetPricing pricing, CancellationToken cancellationToken = default);

    /// <summary>
    /// Update existing pricing
    /// </summary>
    Task UpdateAsync(LeadSheetPricing pricing, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete pricing (if no references exist)
    /// </summary>
    Task DeleteAsync(LeadSheetPricing pricing, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if pricing exists for leadsheet
    /// </summary>
    Task<bool> ExistsForLeadSheetAsync(Guid leadSheetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get pricing statistics by currency
    /// </summary>
    Task<Dictionary<string, PricingStatistics>> GetPricingStatisticsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Pricing statistics for analytics
/// </summary>
public class PricingStatistics
{
    public int TotalCount { get; set; }
    public decimal AveragePrice { get; set; }
    public decimal MinPrice { get; set; }
    public decimal MaxPrice { get; set; }
    public int DiscountedCount { get; set; }
    public decimal AverageDiscount { get; set; }
}