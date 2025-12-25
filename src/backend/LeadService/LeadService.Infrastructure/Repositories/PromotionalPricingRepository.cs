using LeadService.Domain.Entities;
using LeadService.Domain.Repositories;
using LeadService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeadService.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for PromotionalPricing entity
/// Provides promotional campaign management operations
/// </summary>
public class PromotionalPricingRepository : IPromotionalPricingRepository
{
    private readonly LeadServiceDbContext _context;

    public PromotionalPricingRepository(LeadServiceDbContext context)
    {
        _context = context;
    }

    public async Task<PromotionalPricing> AddAsync(PromotionalPricing promotionalPricing, CancellationToken cancellationToken = default)
    {
        await _context.PromotionalPricings.AddAsync(promotionalPricing, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return promotionalPricing;
    }

    public async Task<PromotionalPricing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.PromotionalPricings
            .Include(p => p.LeadSheet)
            .Include(p => p.Currency)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<PromotionalPricing>> GetPromotionsForLeadSheetAsync(
        Guid leadSheetId, 
        CancellationToken cancellationToken = default)
    {
        return await _context.PromotionalPricings
            .Where(p => p.LeadSheetId == leadSheetId)
            .Include(p => p.LeadSheet)
            .Include(p => p.Currency)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PromotionalPricing>> GetPromotionsForLeadSheetAndCurrencyAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default)
    {
        return await _context.PromotionalPricings
            .Where(p => p.LeadSheetId == leadSheetId && p.CurrencyId == currencyId)
            .Include(p => p.LeadSheet)
            .Include(p => p.Currency)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PromotionalPricing>> GetActivePromotionsAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.PromotionalPricings
            .Where(p => p.LeadSheetId == leadSheetId 
                && p.CurrencyId == currencyId
                && p.IsActive 
                && p.StartDate <= now 
                && p.EndDate > now
                && (p.MaxUses == null || p.CurrentUses < p.MaxUses))
            .Include(p => p.LeadSheet)
            .Include(p => p.Currency)
            .OrderByDescending(p => p.DiscountPercentage)
            .ToListAsync(cancellationToken);
    }

    public async Task<PromotionalPricing?> GetByCampaignNameAsync(
        string campaignName, 
        CancellationToken cancellationToken = default)
    {
        return await _context.PromotionalPricings
            .Where(p => p.CampaignName == campaignName)
            .Include(p => p.LeadSheet)
            .Include(p => p.Currency)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PromotionalPricing?> GetByPromoCodeAsync(
        string promoCode, 
        CancellationToken cancellationToken = default)
    {
        // Note: Since PromotionalPricing doesn't have PromoCode property, 
        // we'll search by CampaignName as a workaround
        return await _context.PromotionalPricings
            .Where(p => p.CampaignName == promoCode && p.IsActive)
            .Include(p => p.LeadSheet)
            .Include(p => p.Currency)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<PromotionalPricing>> GetExpiringPromotionsAsync(
        int withinDays, 
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var cutoffDate = now.AddDays(withinDays);

        return await _context.PromotionalPricings
            .Where(p => p.IsActive 
                && p.EndDate > now 
                && p.EndDate <= cutoffDate)
            .Include(p => p.LeadSheet)
            .Include(p => p.Currency)
            .OrderBy(p => p.EndDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PromotionalPricing>> GetPromotionsByTargetAudienceAsync(
        string targetAudience, 
        CancellationToken cancellationToken = default)
    {
        return await _context.PromotionalPricings
            .Where(p => p.TargetAudience != null 
                && p.TargetAudience.Contains(targetAudience))
            .Include(p => p.LeadSheet)
            .Include(p => p.Currency)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PromotionalPricing>> GetExhaustedPromotionsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.PromotionalPricings
            .Where(p => p.MaxUses.HasValue && p.CurrentUses >= p.MaxUses.Value)
            .Include(p => p.LeadSheet)
            .Include(p => p.Currency)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<PromotionalPricingStats> GetPromotionalStatsAsync(
        DateTime fromDate, 
        DateTime toDate, 
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        
        var promotions = await _context.PromotionalPricings
            .Where(p => p.CreatedAt >= fromDate && p.CreatedAt <= toDate)
            .ToListAsync(cancellationToken);

        var totalPromotions = promotions.Count;
        var activePromotions = promotions.Count(p => p.IsActive 
            && p.StartDate <= now 
            && p.EndDate > now);
        var expiredPromotions = promotions.Count(p => p.EndDate <= now);
        var exhaustedPromotions = promotions.Count(p => p.MaxUses.HasValue 
            && p.CurrentUses >= p.MaxUses.Value);

        var totalUsages = promotions.Sum(p => p.CurrentUses);
        var averageDiscountPercentage = promotions.Any() 
            ? promotions.Average(p => p.DiscountPercentage) 
            : 0;

        var mostUsedCampaign = promotions
            .GroupBy(p => p.CampaignName)
            .OrderByDescending(g => g.Sum(p => p.CurrentUses))
            .FirstOrDefault()?.Key;

        // Calculate total discount given (would need order data for exact calculation)
        var totalDiscountGiven = promotions.Sum(p => p.CurrentUses * (p.DiscountPercentage / 100) * 10); // Approximation

        return new PromotionalPricingStats
        {
            TotalPromotions = totalPromotions,
            ActivePromotions = activePromotions,
            ExpiredPromotions = expiredPromotions,
            ExhaustedPromotions = exhaustedPromotions,
            TotalDiscountGiven = totalDiscountGiven,
            TotalUsages = totalUsages,
            MostUsedCampaign = mostUsedCampaign,
            AverageDiscountPercentage = averageDiscountPercentage
        };
    }

    public async Task<PromotionalPricing> UpdateAsync(PromotionalPricing promotionalPricing, CancellationToken cancellationToken = default)
    {
        _context.PromotionalPricings.Update(promotionalPricing);
        await _context.SaveChangesAsync(cancellationToken);
        return promotionalPricing;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var promotionalPricing = await _context.PromotionalPricings.FindAsync(new object[] { id }, cancellationToken);
        if (promotionalPricing == null) return false;
        
        _context.PromotionalPricings.Remove(promotionalPricing);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}