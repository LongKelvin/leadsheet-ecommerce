using LeadService.Domain.Entities;
using LeadService.Domain.Exceptions;
using LeadService.Domain.Repositories;

namespace LeadService.Domain.Services;

/// <summary>
/// Domain service for advanced pricing calculations and business rules
/// </summary>
public class PricingService
{
    private readonly ILeadSheetPricingRepository _pricingRepository;
    private readonly IBulkPricingTierRepository _bulkPricingRepository;
    private readonly IPromotionalPricingRepository _promotionalPricingRepository;
    private readonly IPriceHistoryRepository _priceHistoryRepository;
    private readonly ICurrencyRepository _currencyRepository;

    public PricingService(
        ILeadSheetPricingRepository pricingRepository,
        IBulkPricingTierRepository bulkPricingRepository,
        IPromotionalPricingRepository promotionalPricingRepository,
        IPriceHistoryRepository priceHistoryRepository,
        ICurrencyRepository currencyRepository)
    {
        _pricingRepository = pricingRepository;
        _bulkPricingRepository = bulkPricingRepository;
        _promotionalPricingRepository = promotionalPricingRepository;
        _priceHistoryRepository = priceHistoryRepository;
        _currencyRepository = currencyRepository;
    }

    /// <summary>
    /// Calculate the final price for a leadsheet considering all applicable discounts and promotions
    /// </summary>
    public async Task<PricingCalculationResult> CalculateFinalPriceAsync(
        Guid leadSheetId,
        Guid currencyId,
        int quantity = 1,
        Guid? userId = null,
        string? promoCode = null,
        CancellationToken cancellationToken = default)
    {
        // Get current pricing
        var pricing = await _pricingRepository.GetCurrentPricingAsync(leadSheetId, cancellationToken);
        if (pricing == null)
            throw new DomainException($"No pricing found for leadsheet {leadSheetId}");

        // Check if pricing is in the requested currency
        if (pricing.CurrencyId != currencyId)
            throw new DomainException($"Pricing for leadsheet {leadSheetId} is not available in the requested currency");

        var basePrice = pricing.BasePrice;
        var result = new PricingCalculationResult
        {
            LeadSheetId = leadSheetId,
            CurrencyId = currencyId,
            Quantity = quantity,
            BasePrice = basePrice,
            OriginalTotalPrice = basePrice * quantity
        };

        // Apply existing discount from pricing
        if (pricing.DiscountPercentage > 0)
        {
            var pricingDiscount = Math.Round((basePrice * pricing.DiscountPercentage) / 100, 2);
            result.AddDiscount("Base Pricing Discount", pricingDiscount * quantity, pricing.DiscountPercentage);
        }

        // Apply bulk pricing tiers
        await ApplyBulkPricingAsync(leadSheetId, currencyId, quantity, basePrice, result, cancellationToken);

        // Apply promotional pricing
        await ApplyPromotionalPricingAsync(leadSheetId, currencyId, quantity, basePrice, result, promoCode, userId, cancellationToken);

        // Calculate final totals
        result.CalculateFinalTotals();

        return result;
    }

    /// <summary>
    /// Create price history entry for tracking price changes
    /// </summary>
    public async Task<PriceHistory> CreatePriceHistoryAsync(
        Guid leadSheetId,
        Guid currencyId,
        decimal oldPrice,
        decimal newPrice,
        PriceChangeType changeType,
        string changeReason,
        Guid changedBy,
        DateTime? effectiveFrom = null,
        DateTime? effectiveUntil = null,
        string? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var priceHistory = PriceHistory.Create(
            leadSheetId,
            currencyId,
            oldPrice,
            newPrice,
            changeType,
            changeReason,
            changedBy,
            effectiveFrom,
            effectiveUntil,
            metadata);

        await _priceHistoryRepository.AddAsync(priceHistory, cancellationToken);
        return priceHistory;
    }

    /// <summary>
    /// Get the best available promotional pricing for a leadsheet
    /// </summary>
    public async Task<PromotionalPricing?> GetBestPromotionalPricingAsync(
        Guid leadSheetId,
        Guid currencyId,
        Guid? userId = null,
        string? targetAudience = null,
        CancellationToken cancellationToken = default)
    {
        var promotions = await _promotionalPricingRepository.GetActivePromotionsAsync(
            leadSheetId, currencyId, cancellationToken);

        return promotions
            .Where(p => p.IsCurrentlyValid())
            .Where(p => string.IsNullOrEmpty(p.TargetAudience) || 
                       p.TargetAudience == targetAudience)
            .OrderByDescending(p => p.DiscountPercentage)
            .FirstOrDefault();
    }

    /// <summary>
    /// Get the best applicable bulk pricing tier for a quantity
    /// </summary>
    public async Task<BulkPricingTier?> GetBestBulkPricingTierAsync(
        Guid leadSheetId,
        Guid currencyId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        var tiers = await _bulkPricingRepository.GetActiveTiersAsync(leadSheetId, currencyId, cancellationToken);

        return tiers
            .Where(t => t.AppliesTo(quantity))
            .OrderBy(t => t.Priority)
            .ThenByDescending(t => t.DiscountPercentage)
            .FirstOrDefault();
    }

    /// <summary>
    /// Convert price from one currency to another (placeholder for future currency conversion)
    /// </summary>
    public async Task<decimal> ConvertCurrencyAsync(
        decimal amount,
        Guid fromCurrencyId,
        Guid toCurrencyId,
        CancellationToken cancellationToken = default)
    {
        if (fromCurrencyId == toCurrencyId)
            return amount;

        var fromCurrency = await _currencyRepository.GetByIdAsync(fromCurrencyId, cancellationToken);
        var toCurrency = await _currencyRepository.GetByIdAsync(toCurrencyId, cancellationToken);

        if (fromCurrency == null || toCurrency == null)
            throw new DomainException("Invalid currency for conversion");

        // TODO: Implement real-time currency conversion rates
        // For now, return the same amount as a placeholder
        return amount;
    }

    /// <summary>
    /// Validate pricing business rules
    /// </summary>
    public async Task<PricingValidationResult> ValidatePricingRulesAsync(
        Guid leadSheetId,
        Guid currencyId,
        decimal proposedPrice,
        CancellationToken cancellationToken = default)
    {
        var validation = new PricingValidationResult();

        // Check minimum price rules
        if (proposedPrice < 0)
        {
            validation.AddError("Price cannot be negative");
        }

        // Check currency decimal places
        var currency = await _currencyRepository.GetByIdAsync(currencyId, cancellationToken);
        if (currency != null)
        {
            var maxDecimalPlaces = currency.DecimalPlaces;
            var decimalPlaces = BitConverter.GetBytes(decimal.GetBits(proposedPrice)[3])[2];
            if (decimalPlaces > maxDecimalPlaces)
            {
                validation.AddError($"Price has too many decimal places for {currency.Code}. Maximum: {maxDecimalPlaces}");
            }
        }

        // Check for reasonable price ranges (business rule)
        if (proposedPrice > 1000)
        {
            validation.AddWarning("Price is unusually high. Please verify this is correct.");
        }

        return validation;
    }

    private async Task ApplyBulkPricingAsync(
        Guid leadSheetId,
        Guid currencyId,
        int quantity,
        decimal basePrice,
        PricingCalculationResult result,
        CancellationToken cancellationToken)
    {
        var bestTier = await GetBestBulkPricingTierAsync(leadSheetId, currencyId, quantity, cancellationToken);
        if (bestTier != null)
        {
            var discount = bestTier.CalculateDiscount(basePrice, quantity);
            result.AddDiscount($"Bulk Pricing - {bestTier.TierName}", discount, bestTier.DiscountPercentage);
            result.AppliedBulkTier = bestTier;
        }
    }

    private async Task ApplyPromotionalPricingAsync(
        Guid leadSheetId,
        Guid currencyId,
        int quantity,
        decimal basePrice,
        PricingCalculationResult result,
        string? promoCode,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        var promotion = await GetBestPromotionalPricingAsync(leadSheetId, currencyId, userId, null, cancellationToken);
        if (promotion != null)
        {
            var discount = Math.Round((basePrice * quantity * promotion.DiscountPercentage) / 100, 2);
            result.AddDiscount($"Promotion - {promotion.CampaignName}", discount, promotion.DiscountPercentage);
            result.AppliedPromotion = promotion;
        }
    }
}

/// <summary>
/// Result of pricing calculation with detailed breakdown
/// </summary>
public class PricingCalculationResult
{
    public Guid LeadSheetId { get; set; }
    public Guid CurrencyId { get; set; }
    public int Quantity { get; set; }
    public decimal BasePrice { get; set; }
    public decimal OriginalTotalPrice { get; set; }
    public decimal FinalTotalPrice { get; set; }
    public decimal TotalSavings { get; set; }
    public decimal TotalSavingsPercentage { get; set; }
    
    public List<AppliedDiscount> AppliedDiscounts { get; set; } = new();
    public BulkPricingTier? AppliedBulkTier { get; set; }
    public PromotionalPricing? AppliedPromotion { get; set; }

    public void AddDiscount(string name, decimal amount, decimal percentage)
    {
        AppliedDiscounts.Add(new AppliedDiscount
        {
            Name = name,
            Amount = amount,
            Percentage = percentage
        });
    }

    public void CalculateFinalTotals()
    {
        TotalSavings = AppliedDiscounts.Sum(d => d.Amount);
        FinalTotalPrice = Math.Max(0, OriginalTotalPrice - TotalSavings);
        TotalSavingsPercentage = OriginalTotalPrice > 0 
            ? Math.Round((TotalSavings / OriginalTotalPrice) * 100, 2) 
            : 0;
    }
}

/// <summary>
/// Represents an applied discount in pricing calculation
/// </summary>
public class AppliedDiscount
{
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Result of pricing validation with errors and warnings
/// </summary>
public class PricingValidationResult
{
    public bool IsValid => !Errors.Any();
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();

    public void AddError(string error)
    {
        Errors.Add(error);
    }

    public void AddWarning(string warning)
    {
        Warnings.Add(warning);
    }
}