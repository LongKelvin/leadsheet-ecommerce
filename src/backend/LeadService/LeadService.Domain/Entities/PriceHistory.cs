using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Tracks pricing changes over time for audit and analysis purposes
/// </summary>
public class PriceHistory
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public Guid CurrencyId { get; private set; }
    
    /// <summary>
    /// Previous price before the change
    /// </summary>
    public decimal OldPrice { get; private set; }
    
    /// <summary>
    /// New price after the change
    /// </summary>
    public decimal NewPrice { get; private set; }
    
    /// <summary>
    /// Reason for the price change
    /// </summary>
    public string ChangeReason { get; private set; } = string.Empty;
    
    /// <summary>
    /// Type of price change (base_price, discount, promotion, etc.)
    /// </summary>
    public PriceChangeType ChangeType { get; private set; }
    
    /// <summary>
    /// Who made the price change
    /// </summary>
    public Guid ChangedBy { get; private set; }
    
    /// <summary>
    /// When the price change occurred
    /// </summary>
    public DateTime ChangedAt { get; private set; }
    
    /// <summary>
    /// When the price change becomes effective
    /// </summary>
    public DateTime EffectiveFrom { get; private set; }
    
    /// <summary>
    /// When the price change expires (for promotions)
    /// </summary>
    public DateTime? EffectiveUntil { get; private set; }
    
    /// <summary>
    /// Additional metadata about the price change
    /// </summary>
    public string? Metadata { get; private set; }

    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;
    public Currency Currency { get; private set; } = null!;

    // Private constructor for EF Core
    private PriceHistory() { }

    /// <summary>
    /// Factory method to create price history record
    /// </summary>
    public static PriceHistory Create(
        Guid leadSheetId,
        Guid currencyId,
        decimal oldPrice,
        decimal newPrice,
        PriceChangeType changeType,
        string changeReason,
        Guid changedBy,
        DateTime? effectiveFrom = null,
        DateTime? effectiveUntil = null,
        string? metadata = null)
    {
        if (oldPrice < 0)
            throw new DomainException("Old price cannot be negative");
        if (newPrice < 0)
            throw new DomainException("New price cannot be negative");
        if (string.IsNullOrWhiteSpace(changeReason))
            throw new DomainException("Change reason is required");
        if (effectiveUntil.HasValue && effectiveFrom.HasValue && effectiveUntil < effectiveFrom)
            throw new DomainException("Effective until date cannot be before effective from date");

        var priceHistory = new PriceHistory
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            CurrencyId = currencyId,
            OldPrice = oldPrice,
            NewPrice = newPrice,
            ChangeType = changeType,
            ChangeReason = changeReason,
            ChangedBy = changedBy,
            ChangedAt = DateTime.UtcNow,
            EffectiveFrom = effectiveFrom ?? DateTime.UtcNow,
            EffectiveUntil = effectiveUntil,
            Metadata = metadata
        };

        priceHistory._domainEvents.Add(new PriceHistoryCreatedEvent(
            priceHistory.Id, 
            leadSheetId, 
            oldPrice, 
            newPrice, 
            changeType, 
            changeReason,
            changedBy));

        return priceHistory;
    }

    /// <summary>
    /// Check if this price change is currently effective
    /// </summary>
    public bool IsCurrentlyEffective()
    {
        var now = DateTime.UtcNow;
        return now >= EffectiveFrom && (!EffectiveUntil.HasValue || now <= EffectiveUntil);
    }

    /// <summary>
    /// Calculate the price difference
    /// </summary>
    public decimal GetPriceDifference() => NewPrice - OldPrice;

    /// <summary>
    /// Calculate the price change percentage
    /// </summary>
    public decimal GetPriceChangePercentage()
    {
        if (OldPrice == 0) return 0;
        return Math.Round((GetPriceDifference() / OldPrice) * 100, 2);
    }
}

/// <summary>
/// Types of price changes that can occur
/// </summary>
public enum PriceChangeType
{
    /// <summary>
    /// Base price adjustment
    /// </summary>
    BasePrice = 1,
    
    /// <summary>
    /// Discount application
    /// </summary>
    Discount = 2,
    
    /// <summary>
    /// Promotional pricing
    /// </summary>
    Promotion = 3,
    
    /// <summary>
    /// Bulk pricing tier
    /// </summary>
    BulkPricing = 4,
    
    /// <summary>
    /// Currency conversion rate update
    /// </summary>
    CurrencyConversion = 5,
    
    /// <summary>
    /// Administrative price adjustment
    /// </summary>
    Administrative = 6
}