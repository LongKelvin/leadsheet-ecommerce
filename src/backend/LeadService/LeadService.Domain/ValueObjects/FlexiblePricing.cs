using LeadService.Domain.Exceptions;

namespace LeadService.Domain.ValueObjects;

/// <summary>
/// Represents flexible pricing with base price and discount support
/// </summary>
public class FlexiblePricing : IEquatable<FlexiblePricing>
{
    public decimal BasePrice { get; }
    public decimal? DiscountPrice { get; }
    public string Currency { get; }
    public DateTime? DiscountValidFrom { get; }
    public DateTime? DiscountValidTo { get; }
    public string? DiscountReason { get; } // "Black Friday", "Holiday Sale", etc.
    
    public decimal CurrentPrice => IsDiscountActive ? DiscountPrice ?? BasePrice : BasePrice;
    public bool IsFree => CurrentPrice == 0;
    public bool HasDiscount => DiscountPrice.HasValue && DiscountPrice < BasePrice;
    public bool IsDiscountActive => HasDiscount && IsDiscountDateValid;
    
    private bool IsDiscountDateValid
    {
        get
        {
            var now = DateTime.UtcNow;
            return (!DiscountValidFrom.HasValue || now >= DiscountValidFrom.Value) &&
                   (!DiscountValidTo.HasValue || now <= DiscountValidTo.Value);
        }
    }

    private FlexiblePricing(decimal basePrice, string currency, decimal? discountPrice = null, 
        DateTime? discountValidFrom = null, DateTime? discountValidTo = null, string? discountReason = null)
    {
        BasePrice = basePrice;
        Currency = currency;
        DiscountPrice = discountPrice;
        DiscountValidFrom = discountValidFrom;
        DiscountValidTo = discountValidTo;
        DiscountReason = discountReason;
    }

    public static FlexiblePricing Create(decimal basePrice, string currency = "USD")
    {
        if (basePrice < 0)
            throw new DomainException("Base price cannot be negative");

        if (string.IsNullOrWhiteSpace(currency))
            throw new DomainException("Currency cannot be null or empty");

        return new FlexiblePricing(basePrice, currency.ToUpperInvariant());
    }

    public static FlexiblePricing Free() => new(0, "USD");

    public FlexiblePricing SetDiscount(decimal discountPrice, DateTime? validFrom = null, DateTime? validTo = null, string? reason = null)
    {
        if (discountPrice < 0)
            throw new DomainException("Discount price cannot be negative");

        if (discountPrice >= BasePrice)
            throw new DomainException("Discount price must be lower than base price");

        if (validFrom.HasValue && validTo.HasValue && validFrom > validTo)
            throw new DomainException("Discount valid from date must be before valid to date");

        return new FlexiblePricing(BasePrice, Currency, discountPrice, validFrom, validTo, reason);
    }

    public FlexiblePricing RemoveDiscount()
    {
        return new FlexiblePricing(BasePrice, Currency);
    }

    public bool Equals(FlexiblePricing? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        
        return BasePrice == other.BasePrice &&
               DiscountPrice == other.DiscountPrice &&
               Currency == other.Currency &&
               DiscountValidFrom == other.DiscountValidFrom &&
               DiscountValidTo == other.DiscountValidTo &&
               DiscountReason == other.DiscountReason;
    }

    public override bool Equals(object? obj) => Equals(obj as FlexiblePricing);

    public override int GetHashCode()
    {
        return HashCode.Combine(BasePrice, DiscountPrice, Currency, DiscountValidFrom, DiscountValidTo, DiscountReason);
    }

    public static bool operator ==(FlexiblePricing? left, FlexiblePricing? right) => Equals(left, right);
    public static bool operator !=(FlexiblePricing? left, FlexiblePricing? right) => !Equals(left, right);
}