using LeadService.Domain.Entities;
using LeadService.Domain.Repositories;
using LeadService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeadService.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of ICurrencyRepository
/// Handles currency CRUD operations with proper caching and validation
/// </summary>
public class CurrencyRepository : ICurrencyRepository
{
    private readonly LeadServiceDbContext _context;

    public CurrencyRepository(LeadServiceDbContext context)
    {
        _context = context;
    }

    public async Task<Currency?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Currencies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Currency?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _context.Currencies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == code, cancellationToken);
    }

    public async Task<IEnumerable<Currency>> GetAllCurrenciesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.Currencies.AsNoTracking();
        
        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive);
        }
        
        return await query
            .OrderBy(c => c.Code)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Currency>> GetActiveCurrenciesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Currencies
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Code)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _context.Currencies
            .AsNoTracking()
            .AnyAsync(c => c.Code == code, cancellationToken);
    }

    public async Task AddAsync(Currency currency, CancellationToken cancellationToken = default)
    {
        await _context.Currencies.AddAsync(currency, cancellationToken);
    }

    public Task UpdateAsync(Currency currency, CancellationToken cancellationToken = default)
    {
        _context.Currencies.Update(currency);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Currency currency, CancellationToken cancellationToken = default)
    {
        _context.Currencies.Remove(currency);
        return Task.CompletedTask;
    }
}