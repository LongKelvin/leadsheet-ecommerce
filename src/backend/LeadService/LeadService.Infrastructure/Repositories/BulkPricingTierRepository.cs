using LeadService.Domain.Entities;
using LeadService.Domain.Repositories;
using LeadService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeadService.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for BulkPricingTier entity
/// Provides bulk pricing tier management operations
/// </summary>
public class BulkPricingTierRepository : IBulkPricingTierRepository
{
    private readonly LeadServiceDbContext _context;

    public BulkPricingTierRepository(LeadServiceDbContext context)
    {
        _context = context;
    }

    public async Task<BulkPricingTier> AddAsync(BulkPricingTier tier, CancellationToken cancellationToken = default)
    {
        await _context.BulkPricingTiers.AddAsync(tier, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return tier;
    }

    public async Task<BulkPricingTier> UpdateAsync(BulkPricingTier tier, CancellationToken cancellationToken = default)
    {
        _context.BulkPricingTiers.Update(tier);
        await _context.SaveChangesAsync(cancellationToken);
        return tier;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tier = await _context.BulkPricingTiers.FindAsync(new object[] { id }, cancellationToken);
        if (tier == null) return false;
        
        _context.BulkPricingTiers.Remove(tier);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<BulkPricingTier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.BulkPricingTiers
            .Include(t => t.LeadSheet)
            .Include(t => t.Currency)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<BulkPricingTier>> GetTiersForLeadSheetAsync(
        Guid leadSheetId, 
        CancellationToken cancellationToken = default)
    {
        return await _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId)
            .Include(t => t.LeadSheet)
            .Include(t => t.Currency)
            .OrderBy(t => t.Priority)
            .ThenBy(t => t.MinQuantity)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BulkPricingTier>> GetTiersForLeadSheetAndCurrencyAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default)
    {
        return await _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId && t.CurrencyId == currencyId)
            .Include(t => t.LeadSheet)
            .Include(t => t.Currency)
            .OrderBy(t => t.Priority)
            .ThenBy(t => t.MinQuantity)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BulkPricingTier>> GetActiveTiersAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default)
    {
        return await _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId && t.CurrencyId == currencyId && t.IsActive)
            .Include(t => t.LeadSheet)
            .Include(t => t.Currency)
            .OrderBy(t => t.Priority)
            .ThenBy(t => t.MinQuantity)
            .ToListAsync(cancellationToken);
    }

    public async Task<BulkPricingTier?> GetByTierNameAsync(
        Guid leadSheetId,
        string tierName, 
        CancellationToken cancellationToken = default)
    {
        return await _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId && t.TierName == tierName)
            .Include(t => t.LeadSheet)
            .Include(t => t.Currency)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<BulkPricingTier>> GetTiersForQuantityAsync(
        Guid leadSheetId,
        Guid currencyId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        return await _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId
                && t.CurrencyId == currencyId
                && t.IsActive
                && t.MinQuantity <= quantity
                && (t.MaxQuantity == null || t.MaxQuantity >= quantity))
            .Include(t => t.LeadSheet)
            .Include(t => t.Currency)
            .OrderBy(t => t.Priority)
            .ThenByDescending(t => t.DiscountPercentage)
            .ToListAsync(cancellationToken);
    }

    public async Task<BulkPricingTier?> GetBestTierForQuantityAsync(
        Guid leadSheetId,
        Guid currencyId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        return await _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId
                && t.CurrencyId == currencyId
                && t.IsActive
                && t.MinQuantity <= quantity
                && (t.MaxQuantity == null || t.MaxQuantity >= quantity))
            .Include(t => t.LeadSheet)
            .Include(t => t.Currency)
            .OrderBy(t => t.Priority)
            .ThenByDescending(t => t.DiscountPercentage)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<BulkPricingTier>> GetTiersByPriorityAsync(
        Guid leadSheetId,
        Guid currencyId,
        CancellationToken cancellationToken = default)
    {
        return await _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId && t.CurrencyId == currencyId && t.IsActive)
            .Include(t => t.LeadSheet)
            .Include(t => t.Currency)
            .OrderBy(t => t.Priority)
            .ThenBy(t => t.MinQuantity)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BulkPricingTier>> GetOverlappingTiersAsync(
        Guid leadSheetId,
        Guid currencyId,
        int minQuantity,
        int? maxQuantity,
        CancellationToken cancellationToken = default)
    {
        var query = _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId && t.CurrencyId == currencyId && t.IsActive);

        // Check for overlapping ranges
        if (maxQuantity.HasValue)
        {
            query = query.Where(t =>
                (t.MinQuantity <= maxQuantity && (t.MaxQuantity == null || t.MaxQuantity >= minQuantity)));
        }
        else
        {
            query = query.Where(t =>
                (t.MaxQuantity == null || t.MaxQuantity >= minQuantity));
        }

        return await query
            .Include(t => t.LeadSheet)
            .Include(t => t.Currency)
            .OrderBy(t => t.MinQuantity)
            .ToListAsync(cancellationToken);
    }

    public async Task<BulkPricingStats> GetBulkPricingStatsAsync(
        Guid leadSheetId,
        DateTime fromDate, 
        DateTime toDate, 
        CancellationToken cancellationToken = default)
    {
        var tiers = await _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId)
            .ToListAsync(cancellationToken);

        var activeTiers = tiers.Where(t => t.IsActive).ToList();
        var inactiveTiers = tiers.Where(t => !t.IsActive).ToList();

        return new BulkPricingStats
        {
            TotalTiers = tiers.Count,
            ActiveTiers = activeTiers.Count,
            InactiveTiers = inactiveTiers.Count,
            AverageDiscountPercentage = activeTiers.Any() ? activeTiers.Average(t => t.DiscountPercentage) : 0,
            // Note: Other stats would require order data which is not in this context
            TotalDiscountGiven = 0,
            TotalBulkOrders = 0,
            MostUsedTier = null,
            AverageOrderQuantity = 0,
            LargestSingleOrder = 0
        };
    }

    public async Task ReorderTierPrioritiesAsync(
        Guid leadSheetId,
        Guid currencyId,
        Dictionary<Guid, int> tierPriorities,
        CancellationToken cancellationToken = default)
    {
        var tiers = await _context.BulkPricingTiers
            .Where(t => t.LeadSheetId == leadSheetId && t.CurrencyId == currencyId && tierPriorities.Keys.Contains(t.Id))
            .ToListAsync(cancellationToken);

        foreach (var tier in tiers)
        {
            if (tierPriorities.TryGetValue(tier.Id, out var newPriority))
            {
                tier.UpdateTier(newPriority: newPriority);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}