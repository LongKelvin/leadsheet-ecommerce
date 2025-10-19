using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// LeadSheet pricing entity for flexible pricing with history tracking
/// Replaces embedded FlexiblePricing value object with proper entity relationship
/// Supports pricing changes over time and discount campaigns
/// </summary>
public class LeadSheetPricing
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public decimal BasePrice { get; private set; }
    public Guid CurrencyId { get; private set; }
    public decimal DiscountPercentage { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public DateTime? DiscountStartDate { get; private set; }
    public DateTime? DiscountEndDate { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime EffectiveFrom { get; private set; }
    public DateTime? EffectiveUntil { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;
    public Currency Currency { get; private set; } = null!;

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private LeadSheetPricing() { }

    public static LeadSheetPricing Create(
        Guid leadSheetId,
        decimal basePrice,
        Currency currency,
        DateTime? effectiveFrom = null,
        DateTime? effectiveUntil = null)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        if (basePrice < 0)
            throw new DomainException("Base price cannot be negative");

        if (currency == null)
            throw new DomainException("Currency cannot be null");

        var pricing = new LeadSheetPricing
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            BasePrice = basePrice,
            CurrencyId = currency.Id,
            Currency = currency,
            DiscountPercentage = 0,
            DiscountAmount = 0,
            IsActive = true,
            EffectiveFrom = effectiveFrom ?? DateTime.UtcNow,
            EffectiveUntil = effectiveUntil,
            CreatedAt = DateTime.UtcNow
        };

        pricing._domainEvents.Add(new LeadSheetPricingCreatedEvent(pricing.Id, leadSheetId, basePrice, currency.Id));
        return pricing;
    }

    // Overload for backward compatibility with existing command handlers
    public static LeadSheetPricing Create(
        Guid leadSheetId,
        decimal basePrice,
        Guid currencyId,
        DateTime? effectiveFrom = null)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        if (basePrice < 0)
            throw new DomainException("Base price cannot be negative");

        if (currencyId == Guid.Empty)
            throw new DomainException("CurrencyId cannot be empty");

        var pricing = new LeadSheetPricing
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            BasePrice = basePrice,
            CurrencyId = currencyId,
            DiscountPercentage = 0,
            DiscountAmount = 0,
            IsActive = true,
            EffectiveFrom = effectiveFrom ?? DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        pricing._domainEvents.Add(new LeadSheetPricingCreatedEvent(pricing.Id, leadSheetId, basePrice, currencyId));
        return pricing;
    }



    public void ClearDiscount()
    {
        if (DiscountPercentage == 0) return;

        var oldDiscount = DiscountPercentage;
        DiscountPercentage = 0;
        DiscountAmount = 0;
        DiscountStartDate = null;
        DiscountEndDate = null;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetDiscountRemovedEvent(Id, LeadSheetId, oldDiscount));
    }

    public void UpdateBasePrice(decimal newBasePrice, string? reason = null)
    {
        if (newBasePrice < 0)
            throw new DomainException("Base price cannot be negative");

        var oldPrice = BasePrice;
        BasePrice = newBasePrice;
        UpdatedAt = DateTime.UtcNow;

        // Recalculate discount amount if percentage discount exists
        if (DiscountPercentage > 0)
        {
            DiscountAmount = (DiscountPercentage / 100) * BasePrice;
        }

        _domainEvents.Add(new LeadSheetPriceChangedEvent(Id, LeadSheetId, oldPrice, newBasePrice));
    }

    // Alias method for command handlers
    public void UpdatePrice(decimal newPrice, string? reason = null)
    {
        UpdateBasePrice(newPrice, reason);
    }

    public void Deactivate(DateTime? effectiveUntil = null)
    {
        if (!IsActive) return;

        IsActive = false;
        EffectiveUntil = effectiveUntil ?? DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetPricingDeactivatedEvent(Id, LeadSheetId));
    }

    public void Activate()
    {
        if (IsActive) return;

        IsActive = true;
        EffectiveUntil = null; // Remove expiry when reactivating
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetPricingActivatedEvent(Id, LeadSheetId));
    }

    public void UpdateEffectivePeriod(DateTime effectiveFrom, DateTime? effectiveUntil = null)
    {
        if (effectiveUntil.HasValue && effectiveFrom > effectiveUntil)
            throw new DomainException("Effective start date cannot be after end date");

        EffectiveFrom = effectiveFrom;
        EffectiveUntil = effectiveUntil;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetPricingPeriodUpdatedEvent(Id, LeadSheetId, effectiveFrom, effectiveUntil));
    }

    public void SetDiscount(decimal discountPercentage, DateTime? startDate = null, DateTime? endDate = null, string? reason = null)
    {
        if (discountPercentage < 0 || discountPercentage > 100)
            throw new DomainException("Discount percentage must be between 0 and 100");
        if (startDate.HasValue && endDate.HasValue && startDate > endDate)
            throw new DomainException("Discount start date cannot be after end date");

        var oldDiscountPercentage = DiscountPercentage;
        
        DiscountPercentage = discountPercentage;
        DiscountAmount = (discountPercentage / 100) * BasePrice;
        DiscountStartDate = startDate ?? DateTime.UtcNow;
        DiscountEndDate = endDate;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new LeadSheetDiscountAppliedEvent(
            Id, LeadSheetId, DiscountPercentage, DiscountAmount, 
            DiscountStartDate.Value, DiscountEndDate ?? DateTime.MaxValue));
    }

    // Computed properties
    public decimal CurrentPrice => HasActiveDiscount 
        ? Math.Max(0, BasePrice - DiscountAmount) 
        : BasePrice;

    public bool IsFree => BasePrice == 0;

    public bool HasActiveDiscount => IsActive && 
        DiscountAmount > 0 && 
        IsWithinDiscountPeriod;

    private bool IsWithinDiscountPeriod
    {
        get
        {
            var now = DateTime.UtcNow;
            var startValid = DiscountStartDate == null || now >= DiscountStartDate;
            var endValid = DiscountEndDate == null || now <= DiscountEndDate;
            return startValid && endValid;
        }
    }

    public decimal SavingsAmount => HasActiveDiscount ? DiscountAmount : 0;

    public string GetPriceDisplay()
    {
        if (Currency == null)
            return IsFree ? "Free" : $"{BasePrice:F2}";

        var formattedPrice = Currency.FormatAmount(CurrentPrice);
        if (IsFree) return "Free";
        if (!HasActiveDiscount) return formattedPrice;

        var originalPrice = Currency.FormatAmount(BasePrice);
        return $"{formattedPrice} (was {originalPrice})";
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

// Additional pricing events
public record LeadSheetPricingCreatedEvent(Guid PricingId, Guid LeadSheetId, decimal BasePrice, Guid CurrencyId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetDiscountAppliedEvent(Guid PricingId, Guid LeadSheetId, decimal DiscountPercentage, decimal DiscountAmount, DateTime StartDate, DateTime EndDate) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetDiscountRemovedEvent(Guid PricingId, Guid LeadSheetId, decimal OldDiscountPercentage) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetPriceChangedEvent(Guid PricingId, Guid LeadSheetId, decimal OldPrice, decimal NewPrice) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetPricingDeactivatedEvent(Guid PricingId, Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetPricingActivatedEvent(Guid PricingId, Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetPricingPeriodUpdatedEvent(Guid PricingId, Guid LeadSheetId, DateTime EffectiveFrom, DateTime? EffectiveUntil) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}