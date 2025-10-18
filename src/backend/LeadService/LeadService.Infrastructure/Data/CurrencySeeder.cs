using LeadService.Domain.Entities;
using LeadService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LeadService.Infrastructure.Data;

/// <summary>
/// Seeds initial data for the LeadService database including currencies and reference data
/// </summary>
public static class CurrencySeeder
{
    /// <summary>
    /// Seeds predefined currencies with proper ISO codes and VND support
    /// </summary>
    public static async Task SeedCurrenciesAsync(LeadServiceDbContext context)
    {
        if (await context.Currencies.AnyAsync())
        {
            return; // Already seeded
        }

        var currencies = new List<Currency>
        {
            Currency.USD(),
            Currency.EUR(),
            Currency.GBP(),
            Currency.CAD(),
            Currency.AUD(),
            Currency.VND()
        };

        await context.Currencies.AddRangeAsync(currencies);
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Seeds sample pricing data for testing and development
    /// </summary>
    public static async Task SeedSamplePricingAsync(LeadServiceDbContext context)
    {
        if (await context.LeadSheetPricings.AnyAsync())
        {
            return; // Already seeded
        }

        // Get USD currency for sample pricing
        var usdCurrency = await context.Currencies.FirstOrDefaultAsync(c => c.Code == "USD");
        if (usdCurrency == null) return;

        // Get first leadsheet for sample pricing
        var firstLeadSheet = await context.LeadSheets.FirstOrDefaultAsync();
        if (firstLeadSheet == null) return;

        var samplePricing = LeadSheetPricing.Create(
            leadSheetId: firstLeadSheet.Id,
            currencyId: usdCurrency.Id,
            basePrice: 4.99m
        );

        // Add a discount for demonstration (20% off)
        samplePricing.SetDiscount(
            discountPercentage: 20m,  // 20% discount
            startDate: DateTime.UtcNow,
            endDate: DateTime.UtcNow.AddDays(30),
            reason: "Sample discount for demonstration"
        );

        await context.LeadSheetPricings.AddAsync(samplePricing);
        await context.SaveChangesAsync();
    }
}