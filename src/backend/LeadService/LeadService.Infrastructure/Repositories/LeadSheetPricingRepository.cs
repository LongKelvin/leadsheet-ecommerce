using LeadService.Domain.Entities;
using LeadService.Domain.Repositories;
using LeadService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeadService.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of ILeadSheetPricingRepository
/// Handles leadsheet pricing operations with discount calculations and currency support
/// </summary>
public class LeadSheetPricingRepository : ILeadSheetPricingRepository
{
    private readonly LeadServiceDbContext _context;

    public LeadSheetPricingRepository(LeadServiceDbContext context)
    {
        _context = context;
    }

    public async Task<LeadSheetPricing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Include(p => p.LeadSheet)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<LeadSheetPricing?> GetCurrentPricingAsync(Guid leadSheetId, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Where(p => p.LeadSheetId == leadSheetId 
                       && p.IsActive 
                       && p.EffectiveFrom <= DateTime.UtcNow
                       && (p.EffectiveUntil == null || p.EffectiveUntil > DateTime.UtcNow))
            .OrderByDescending(p => p.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheetPricing>> GetByLeadSheetIdAsync(Guid leadSheetId, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Where(p => p.LeadSheetId == leadSheetId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<LeadSheetPricing?> GetActiveByLeadSheetIdAsync(Guid leadSheetId, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Include(p => p.LeadSheet)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.LeadSheetId == leadSheetId && p.IsActive, cancellationToken);
    }

    public async Task<IEnumerable<LeadSheetPricing>> GetAllByLeadSheetIdAsync(Guid leadSheetId, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Include(p => p.LeadSheet)
            .AsNoTracking()
            .Where(p => p.LeadSheetId == leadSheetId)
            .OrderBy(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheetPricing>> GetActivePricingAsync(CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Include(p => p.LeadSheet)
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.BasePrice)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheetPricing>> GetByCurrencyAsync(Guid currencyId, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Include(p => p.LeadSheet)
            .AsNoTracking()
            .Where(p => p.CurrencyId == currencyId && p.IsActive)
            .OrderBy(p => p.BasePrice)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheetPricing>> GetByPriceRangeAsync(decimal minPrice, decimal maxPrice, Guid? currencyId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Include(p => p.LeadSheet)
            .AsNoTracking()
            .Where(p => p.IsActive && p.BasePrice >= minPrice && p.BasePrice <= maxPrice);

        if (currencyId.HasValue)
        {
            query = query.Where(p => p.CurrencyId == currencyId.Value);
        }

        return await query
            .OrderBy(p => p.BasePrice)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheetPricing>> GetDiscountedPricingAsync(CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Include(p => p.LeadSheet)
            .AsNoTracking()
            .Where(p => p.IsActive && 
                        p.DiscountAmount > 0 &&
                        (p.DiscountStartDate == null || p.DiscountStartDate <= DateTime.UtcNow) &&
                        (p.DiscountEndDate == null || p.DiscountEndDate >= DateTime.UtcNow))
            .OrderByDescending(p => p.DiscountPercentage)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<LeadSheetPricing>> GetExpiringDiscountsAsync(int withinDays, CancellationToken cancellationToken = default)
    {
        var currentDate = DateTime.UtcNow;
        var expiryDate = currentDate.AddDays(withinDays);

        return await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .Include(p => p.LeadSheet)
            .AsNoTracking()
            .Where(p => p.IsActive &&
                       p.DiscountAmount > 0 &&
                       p.DiscountEndDate != null &&
                       p.DiscountEndDate >= currentDate &&
                       p.DiscountEndDate <= expiryDate)
            .OrderBy(p => p.DiscountEndDate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(LeadSheetPricing pricing, CancellationToken cancellationToken = default)
    {
        await _context.LeadSheetPricings.AddAsync(pricing, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(LeadSheetPricing pricing, CancellationToken cancellationToken = default)
    {
        // Check if entity is already being tracked
        var trackedEntity = _context.ChangeTracker.Entries<LeadSheetPricing>()
            .FirstOrDefault(e => e.Entity.Id == pricing.Id);
            
        if (trackedEntity != null)
        {
            // Update the already tracked entity instead of trying to attach a new one
            _context.Entry(trackedEntity.Entity).CurrentValues.SetValues(pricing);
        }
        else
        {
            // Entity not tracked, safe to update
            _context.LeadSheetPricings.Update(pricing);
        }
        
        return Task.CompletedTask;
    }

    public Task DeleteAsync(LeadSheetPricing pricing, CancellationToken cancellationToken = default)
    {
        _context.LeadSheetPricings.Remove(pricing);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistsForLeadSheetAsync(Guid leadSheetId, CancellationToken cancellationToken = default)
    {
        return await _context.LeadSheetPricings
            .AsNoTracking()
            .AnyAsync(p => p.LeadSheetId == leadSheetId && p.IsActive, cancellationToken);
    }

    public async Task<Dictionary<string, PricingStatistics>> GetPricingStatisticsAsync(CancellationToken cancellationToken = default)
    {
        var stats = await _context.LeadSheetPricings
            .Include(p => p.Currency)
            .AsNoTracking()
            .Where(p => p.IsActive)
            .GroupBy(p => p.Currency.Code)
            .Select(g => new
            {
                CurrencyCode = g.Key,
                Count = g.Count(),
                MinPrice = g.Min(p => p.BasePrice),
                MaxPrice = g.Max(p => p.BasePrice),
                AveragePrice = g.Average(p => p.BasePrice),
                DiscountedCount = g.Count(p => p.DiscountAmount > 0),
                AverageDiscount = g.Where(p => p.DiscountAmount > 0).Average(p => (double?)p.DiscountPercentage) ?? 0.0
            })
            .ToListAsync(cancellationToken);

        return stats.ToDictionary(
            s => s.CurrencyCode,
            s => new PricingStatistics
            {
                TotalCount = s.Count,
                MinPrice = s.MinPrice,
                MaxPrice = s.MaxPrice,
                AveragePrice = s.AveragePrice,
                DiscountedCount = s.DiscountedCount,
                AverageDiscount = (decimal)s.AverageDiscount
            });
    }
}