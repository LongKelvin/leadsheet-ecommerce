using LeadService.Domain.Entities;

namespace LeadService.Domain.Repositories;

/// <summary>
/// Repository interface for promotional pricing entities
/// </summary>
public interface IPromotionalPricingRepository
{
    /// <summary>
    /// Add a new promotional pricing
    /// </summary>
    Task<PromotionalPricing> AddAsync(PromotionalPricing promotionalPricing, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get promotional pricing by ID
    /// </summary>
    Task<PromotionalPricing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all promotional pricing for a leadsheet
    /// </summary>
    Task<IEnumerable<PromotionalPricing>> GetPromotionsForLeadSheetAsync(
        Guid leadSheetId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get promotional pricing for a specific leadsheet and currency
    /// </summary>
    Task<IEnumerable<PromotionalPricing>> GetPromotionsForLeadSheetAndCurrencyAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get currently active promotions for a leadsheet and currency
    /// </summary>
    Task<IEnumerable<PromotionalPricing>> GetActivePromotionsAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get promotional pricing by campaign name
    /// </summary>
    Task<PromotionalPricing?> GetByCampaignNameAsync(
        string campaignName, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get promotional pricing by promo code
    /// </summary>
    Task<PromotionalPricing?> GetByPromoCodeAsync(
        string promoCode, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get promotions that are expiring within a specified number of days
    /// </summary>
    Task<IEnumerable<PromotionalPricing>> GetExpiringPromotionsAsync(
        int withinDays, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get promotions by target audience
    /// </summary>
    Task<IEnumerable<PromotionalPricing>> GetPromotionsByTargetAudienceAsync(
        string targetAudience, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get promotions that have reached their usage limit
    /// </summary>
    Task<IEnumerable<PromotionalPricing>> GetExhaustedPromotionsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get promotional pricing statistics for reporting
    /// </summary>
    Task<PromotionalPricingStats> GetPromotionalStatsAsync(
        DateTime fromDate, 
        DateTime toDate, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update an existing promotional pricing
    /// </summary>
    Task<PromotionalPricing> UpdateAsync(PromotionalPricing promotionalPricing, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete a promotional pricing
    /// </summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Statistics for promotional pricing reporting
/// </summary>
public class PromotionalPricingStats
{
    public int TotalPromotions { get; set; }
    public int ActivePromotions { get; set; }
    public int ExpiredPromotions { get; set; }
    public int ExhaustedPromotions { get; set; }
    public decimal TotalDiscountGiven { get; set; }
    public int TotalUsages { get; set; }
    public string? MostUsedCampaign { get; set; }
    public decimal AverageDiscountPercentage { get; set; }
}