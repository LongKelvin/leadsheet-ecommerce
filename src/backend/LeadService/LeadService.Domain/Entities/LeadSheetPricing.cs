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
    public string Currency { get; private set; } = "USD";
    public decimal DiscountPercentage { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public DateTime? DiscountStartDate { get; private set; }
    public DateTime? DiscountEndDate { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime EffectiveFrom { get; private set; }
    public DateTime? EffectiveUntil { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private LeadSheetPricing() { }

    public static LeadSheetPricing Create(
        Guid leadSheetId,
        decimal basePrice,
        string currency = "USD",
        DateTime? effectiveFrom = null)
    {
        if (leadSheetId == Guid.Empty)
            throw new DomainException("LeadSheetId cannot be empty");

        if (basePrice < 0)
            throw new DomainException("Base price cannot be negative");

        if (string.IsNullOrWhiteSpace(currency))
            throw new DomainException("Currency cannot be null or empty");

        var validCurrencies = new[] { "USD", "EUR", "GBP", "CAD", "AUD" };
        if (!validCurrencies.Contains(currency.ToUpper()))
            throw new DomainException($"Unsupported currency: {currency}");

        var pricing = new LeadSheetPricing
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            BasePrice = basePrice,
            Currency = currency.ToUpper(),
            DiscountPercentage = 0,
            DiscountAmount = 0,
            IsActive = true,
            EffectiveFrom = effectiveFrom ?? DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        pricing._domainEvents.Add(new LeadSheetPricingCreatedEvent(pricing.Id, leadSheetId, basePrice, currency));
        return pricing;
    }

    public void SetDiscount(decimal discountPercentage, DateTime startDate, DateTime endDate)
    {
        if (discountPercentage < 0 || discountPercentage > 100)
            throw new DomainException("Discount percentage must be between 0 and 100");

        if (startDate >= endDate)
            throw new DomainException("Discount start date must be before end date");

        if (endDate <= DateTime.UtcNow)
            throw new DomainException("Discount end date must be in the future");

        DiscountPercentage = discountPercentage;
        DiscountAmount = BasePrice * (discountPercentage / 100);
        DiscountStartDate = startDate;
        DiscountEndDate = endDate;

        _domainEvents.Add(new LeadSheetDiscountAppliedEvent(
            Id, LeadSheetId, discountPercentage, DiscountAmount, startDate, endDate));
    }

    public void ClearDiscount()
    {
        if (DiscountPercentage == 0) return;

        var oldDiscount = DiscountPercentage;
        DiscountPercentage = 0;
        DiscountAmount = 0;
        DiscountStartDate = null;
        DiscountEndDate = null;

        _domainEvents.Add(new LeadSheetDiscountRemovedEvent(Id, LeadSheetId, oldDiscount));
    }

    public void UpdateBasePrice(decimal newBasePrice)
    {
        if (newBasePrice < 0)
            throw new DomainException("Base price cannot be negative");

        var oldPrice = BasePrice;
        BasePrice = newBasePrice;

        // Recalculate discount amount if discount is active
        if (HasActiveDiscount)
        {
            DiscountAmount = BasePrice * (DiscountPercentage / 100);
        }

        _domainEvents.Add(new LeadSheetPriceChangedEvent(Id, LeadSheetId, oldPrice, newBasePrice));
    }

    public void Deactivate(DateTime effectiveUntil)
    {
        if (!IsActive) return;

        IsActive = false;
        EffectiveUntil = effectiveUntil;

        _domainEvents.Add(new LeadSheetPricingDeactivatedEvent(Id, LeadSheetId));
    }

    // Computed properties - matching FlexiblePricing behavior
    public decimal CurrentPrice
    {
        get
        {
            if (!HasActiveDiscount) return BasePrice;
            return BasePrice - DiscountAmount;
        }
    }

    public bool IsFree => BasePrice == 0;

    public bool HasDiscount => DiscountPercentage > 0;

    public bool HasActiveDiscount
    {
        get
        {
            if (!HasDiscount) return false;
            if (!DiscountStartDate.HasValue || !DiscountEndDate.HasValue) return false;

            var now = DateTime.UtcNow;
            return now >= DiscountStartDate && now <= DiscountEndDate;
        }
    }

    public decimal SavingsAmount => HasActiveDiscount ? DiscountAmount : 0;

    public string GetPriceDisplay()
    {
        var symbol = Currency switch
        {
            "USD" => "$",
            "EUR" => "€",
            "GBP" => "£",
            "CAD" => "C$",
            "AUD" => "A$",
            _ => Currency + " "
        };

        if (IsFree) return "Free";
        if (!HasActiveDiscount) return $"{symbol}{BasePrice:F2}";

        return $"{symbol}{CurrentPrice:F2} (was {symbol}{BasePrice:F2})";
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

// Additional pricing events
public record LeadSheetPricingCreatedEvent(Guid PricingId, Guid LeadSheetId, decimal BasePrice, string Currency) : IDomainEvent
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