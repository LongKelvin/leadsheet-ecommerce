using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Represents volume-based pricing tiers for bulk purchases
/// </summary>
public class BulkPricingTier
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public Guid CurrencyId { get; private set; }
    
    /// <summary>
    /// Minimum quantity required for this tier
    /// </summary>
    public int MinQuantity { get; private set; }
    
    /// <summary>
    /// Maximum quantity for this tier (null = no maximum)
    /// </summary>
    public int? MaxQuantity { get; private set; }
    
    /// <summary>
    /// Discount percentage for this tier
    /// </summary>
    public decimal DiscountPercentage { get; private set; }
    
    /// <summary>
    /// Fixed discount amount (alternative to percentage)
    /// </summary>
    public decimal? FixedDiscountAmount { get; private set; }
    
    /// <summary>
    /// Tier name for display purposes
    /// </summary>
    public string TierName { get; private set; } = string.Empty;
    
    /// <summary>
    /// Description of the tier benefits
    /// </summary>
    public string? Description { get; private set; }
    
    /// <summary>
    /// Whether this tier is currently active
    /// </summary>
    public bool IsActive { get; private set; }
    
    /// <summary>
    /// Priority order for tier evaluation (lower numbers = higher priority)
    /// </summary>
    public int Priority { get; private set; }
    
    /// <summary>
    /// Who created this tier
    /// </summary>
    public Guid CreatedBy { get; private set; }
    
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;
    public Currency Currency { get; private set; } = null!;

    // Private constructor for EF Core
    private BulkPricingTier() { }

    /// <summary>
    /// Factory method to create bulk pricing tier
    /// </summary>
    public static BulkPricingTier Create(
        Guid leadSheetId,
        Guid currencyId,
        int minQuantity,
        int? maxQuantity,
        decimal discountPercentage,
        string tierName,
        Guid createdBy,
        decimal? fixedDiscountAmount = null,
        string? description = null,
        int priority = 0)
    {
        ValidateInputs(minQuantity, maxQuantity, discountPercentage, tierName, fixedDiscountAmount);

        var tier = new BulkPricingTier
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            CurrencyId = currencyId,
            MinQuantity = minQuantity,
            MaxQuantity = maxQuantity,
            DiscountPercentage = discountPercentage,
            FixedDiscountAmount = fixedDiscountAmount,
            TierName = tierName,
            Description = description,
            IsActive = true,
            Priority = priority,
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow
        };

        tier._domainEvents.Add(new BulkPricingTierCreatedEvent(
            tier.Id,
            leadSheetId,
            minQuantity,
            maxQuantity,
            discountPercentage,
            tierName,
            createdBy));

        return tier;
    }

    /// <summary>
    /// Check if this tier applies to the given quantity
    /// </summary>
    public bool AppliesTo(int quantity)
    {
        return IsActive &&
               quantity >= MinQuantity &&
               (!MaxQuantity.HasValue || quantity <= MaxQuantity.Value);
    }

    /// <summary>
    /// Calculate the discount amount for the given base price and quantity
    /// </summary>
    public decimal CalculateDiscount(decimal basePrice, int quantity)
    {
        if (!AppliesTo(quantity))
            return 0;

        if (FixedDiscountAmount.HasValue)
        {
            return FixedDiscountAmount.Value * quantity;
        }

        return Math.Round((basePrice * quantity * DiscountPercentage) / 100, 2);
    }

    /// <summary>
    /// Calculate the final price after applying this tier's discount
    /// </summary>
    public decimal CalculateFinalPrice(decimal basePrice, int quantity)
    {
        if (!AppliesTo(quantity))
            return basePrice * quantity;

        var totalPrice = basePrice * quantity;
        var discount = CalculateDiscount(basePrice, quantity);
        return Math.Max(0, totalPrice - discount);
    }

    /// <summary>
    /// Update tier configuration
    /// </summary>
    public void UpdateTier(
        int? newMinQuantity = null,
        int? newMaxQuantity = null,
        decimal? newDiscountPercentage = null,
        decimal? newFixedDiscountAmount = null,
        string? newTierName = null,
        string? newDescription = null,
        int? newPriority = null)
    {
        if (newMinQuantity.HasValue)
        {
            if (newMinQuantity.Value <= 0)
                throw new DomainException("Minimum quantity must be greater than 0");
            MinQuantity = newMinQuantity.Value;
        }

        if (newMaxQuantity.HasValue)
        {
            if (newMaxQuantity.Value <= MinQuantity)
                throw new DomainException("Maximum quantity must be greater than minimum quantity");
            MaxQuantity = newMaxQuantity.Value;
        }

        if (newDiscountPercentage.HasValue)
        {
            if (newDiscountPercentage.Value < 0 || newDiscountPercentage.Value > 100)
                throw new DomainException("Discount percentage must be between 0 and 100");
            DiscountPercentage = newDiscountPercentage.Value;
        }

        if (newFixedDiscountAmount.HasValue)
        {
            if (newFixedDiscountAmount.Value < 0)
                throw new DomainException("Fixed discount amount cannot be negative");
            FixedDiscountAmount = newFixedDiscountAmount.Value;
        }

        if (!string.IsNullOrWhiteSpace(newTierName))
        {
            TierName = newTierName;
        }

        if (newDescription != null)
        {
            Description = newDescription;
        }

        if (newPriority.HasValue)
        {
            Priority = newPriority.Value;
        }

        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new BulkPricingTierUpdatedEvent(Id, LeadSheetId));
    }

    /// <summary>
    /// Activate this tier
    /// </summary>
    public void Activate()
    {
        if (IsActive) return;

        IsActive = true;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new BulkPricingTierActivatedEvent(Id, LeadSheetId));
    }

    /// <summary>
    /// Deactivate this tier
    /// </summary>
    public void Deactivate(string reason)
    {
        if (!IsActive) return;

        IsActive = false;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new BulkPricingTierDeactivatedEvent(Id, LeadSheetId, reason));
    }

    /// <summary>
    /// Get the savings amount compared to regular pricing
    /// </summary>
    public decimal GetSavingsAmount(decimal basePrice, int quantity)
    {
        var regularPrice = basePrice * quantity;
        var discountedPrice = CalculateFinalPrice(basePrice, quantity);
        return regularPrice - discountedPrice;
    }

    /// <summary>
    /// Get the savings percentage compared to regular pricing
    /// </summary>
    public decimal GetSavingsPercentage(decimal basePrice, int quantity)
    {
        var regularPrice = basePrice * quantity;
        if (regularPrice == 0) return 0;

        var savings = GetSavingsAmount(basePrice, quantity);
        return Math.Round((savings / regularPrice) * 100, 2);
    }

    private static void ValidateInputs(
        int minQuantity,
        int? maxQuantity,
        decimal discountPercentage,
        string tierName,
        decimal? fixedDiscountAmount)
    {
        if (minQuantity <= 0)
            throw new DomainException("Minimum quantity must be greater than 0");
        if (maxQuantity.HasValue && maxQuantity.Value <= minQuantity)
            throw new DomainException("Maximum quantity must be greater than minimum quantity");
        if (discountPercentage < 0 || discountPercentage > 100)
            throw new DomainException("Discount percentage must be between 0 and 100");
        if (string.IsNullOrWhiteSpace(tierName))
            throw new DomainException("Tier name is required");
        if (fixedDiscountAmount.HasValue && fixedDiscountAmount.Value < 0)
            throw new DomainException("Fixed discount amount cannot be negative");
    }
}