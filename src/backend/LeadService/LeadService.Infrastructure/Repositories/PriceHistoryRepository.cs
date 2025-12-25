using LeadService.Domain.Entities;
using LeadService.Domain.Repositories;
using LeadService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeadService.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for PriceHistory entity
/// Provides price history audit trail operations
/// </summary>
public class PriceHistoryRepository : IPriceHistoryRepository
{
    private readonly LeadServiceDbContext _context;

    public PriceHistoryRepository(LeadServiceDbContext context)
    {
        _context = context;
    }

    public async Task<PriceHistory> AddAsync(PriceHistory priceHistory, CancellationToken cancellationToken = default)
    {
        await _context.PriceHistories.AddAsync(priceHistory, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return priceHistory;
    }

    public async Task<PriceHistory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.PriceHistories
            .Include(ph => ph.LeadSheet)
            .Include(ph => ph.Currency)
            .FirstOrDefaultAsync(ph => ph.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<PriceHistory>> GetHistoryForLeadSheetAsync(
        Guid leadSheetId, 
        CancellationToken cancellationToken = default)
    {
        return await _context.PriceHistories
            .Where(ph => ph.LeadSheetId == leadSheetId)
            .Include(ph => ph.LeadSheet)
            .Include(ph => ph.Currency)
            .OrderByDescending(ph => ph.ChangedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PriceHistory>> GetHistoryForLeadSheetAndCurrencyAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default)
    {
        return await _context.PriceHistories
            .Where(ph => ph.LeadSheetId == leadSheetId && ph.CurrencyId == currencyId)
            .Include(ph => ph.LeadSheet)
            .Include(ph => ph.Currency)
            .OrderByDescending(ph => ph.ChangedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PriceHistory>> GetCurrentlyEffectiveAsync(
        Guid leadSheetId, 
        Guid currencyId, 
        CancellationToken cancellationToken = default)
    {
        return await _context.PriceHistories
            .Where(ph => ph.LeadSheetId == leadSheetId 
                && ph.CurrencyId == currencyId
                && ph.EffectiveFrom <= DateTime.UtcNow
                && (ph.EffectiveUntil == null || ph.EffectiveUntil > DateTime.UtcNow))
            .Include(ph => ph.LeadSheet)
            .Include(ph => ph.Currency)
            .OrderByDescending(ph => ph.ChangedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PriceHistory>> GetHistoryForDateRangeAsync(
        Guid leadSheetId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.PriceHistories
            .Where(ph => ph.LeadSheetId == leadSheetId
                && ph.ChangedAt >= fromDate
                && ph.ChangedAt <= toDate)
            .Include(ph => ph.LeadSheet)
            .Include(ph => ph.Currency)
            .OrderByDescending(ph => ph.ChangedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<PriceHistory>> GetHistoryByChangeTypeAsync(
        Guid leadSheetId,
        PriceChangeType changeType,
        CancellationToken cancellationToken = default)
    {
        return await _context.PriceHistories
            .Where(ph => ph.LeadSheetId == leadSheetId && ph.ChangeType == changeType)
            .Include(ph => ph.LeadSheet)
            .Include(ph => ph.Currency)
            .OrderByDescending(ph => ph.ChangedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<PriceHistory?> GetLatestPriceChangeAsync(
        Guid leadSheetId,
        Guid currencyId,
        CancellationToken cancellationToken = default)
    {
        return await _context.PriceHistories
            .Where(ph => ph.LeadSheetId == leadSheetId && ph.CurrencyId == currencyId)
            .Include(ph => ph.LeadSheet)
            .Include(ph => ph.Currency)
            .OrderByDescending(ph => ph.ChangedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PriceHistory> UpdateAsync(PriceHistory priceHistory, CancellationToken cancellationToken = default)
    {
        _context.PriceHistories.Update(priceHistory);
        await _context.SaveChangesAsync(cancellationToken);
        return priceHistory;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var priceHistory = await _context.PriceHistories.FindAsync(new object[] { id }, cancellationToken);
        if (priceHistory == null) return false;
        
        _context.PriceHistories.Remove(priceHistory);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}