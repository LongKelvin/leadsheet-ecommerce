using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Represents promotional pricing campaigns for leadsheets
/// </summary>
public class PromotionalPricing
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public Guid CurrencyId { get; private set; }
    
    /// <summary>
    /// Campaign name for the promotion
    /// </summary>
    public string CampaignName { get; private set; } = string.Empty;
    
    /// <summary>
    /// Promotional price (final price after discount)
    /// </summary>
    public decimal PromotionalPrice { get; private set; }
    
    /// <summary>
    /// Discount percentage applied
    /// </summary>
    public decimal DiscountPercentage { get; private set; }
    
    /// <summary>
    /// When the promotion starts
    /// </summary>
    public DateTime StartDate { get; private set; }
    
    /// <summary>
    /// When the promotion ends
    /// </summary>
    public DateTime EndDate { get; private set; }
    
    /// <summary>
    /// Maximum number of uses for this promotion (null = unlimited)
    /// </summary>
    public int? MaxUses { get; private set; }
    
    /// <summary>
    /// Current number of times this promotion has been used
    /// </summary>
    public int CurrentUses { get; private set; }
    
    /// <summary>
    /// Whether the promotion is currently active
    /// </summary>
    public bool IsActive { get; private set; }
    
    /// <summary>
    /// Target audience for the promotion (e.g., "new_customers", "premium_members")
    /// </summary>
    public string? TargetAudience { get; private set; }
    
    /// <summary>
    /// Promotion description for marketing purposes
    /// </summary>
    public string? Description { get; private set; }
    
    /// <summary>
    /// Who created this promotion
    /// </summary>
    public Guid CreatedBy { get; private set; }
    
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation properties
    public LeadSheet LeadSheet { get; private set; } = null!;
    public Currency Currency { get; private set; } = null!;

    // Private constructor for EF Core
    private PromotionalPricing() { }

    /// <summary>
    /// Factory method to create promotional pricing
    /// </summary>
    public static PromotionalPricing Create(
        Guid leadSheetId,
        Guid currencyId,
        string campaignName,
        decimal promotionalPrice,
        decimal discountPercentage,
        DateTime startDate,
        DateTime endDate,
        Guid createdBy,
        int? maxUses = null,
        string? targetAudience = null,
        string? description = null)
    {
        ValidateInputs(campaignName, promotionalPrice, discountPercentage, startDate, endDate);

        var promotion = new PromotionalPricing
        {
            Id = Guid.NewGuid(),
            LeadSheetId = leadSheetId,
            CurrencyId = currencyId,
            CampaignName = campaignName,
            PromotionalPrice = promotionalPrice,
            DiscountPercentage = discountPercentage,
            StartDate = startDate,
            EndDate = endDate,
            MaxUses = maxUses,
            CurrentUses = 0,
            IsActive = true,
            TargetAudience = targetAudience,
            Description = description,
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow
        };

        promotion._domainEvents.Add(new PromotionalPricingCreatedEvent(
            promotion.Id,
            leadSheetId,
            campaignName,
            promotionalPrice,
            discountPercentage,
            startDate,
            endDate,
            createdBy));

        return promotion;
    }

    /// <summary>
    /// Check if the promotion is currently valid and can be used
    /// </summary>
    public bool IsCurrentlyValid()
    {
        var now = DateTime.UtcNow;
        return IsActive &&
               now >= StartDate &&
               now <= EndDate &&
               (!MaxUses.HasValue || CurrentUses < MaxUses.Value);
    }

    /// <summary>
    /// Apply the promotion (increment usage count)
    /// </summary>
    public void ApplyPromotion(Guid userId)
    {
        if (!IsCurrentlyValid())
            throw new DomainException("Promotion is not currently valid");

        CurrentUses++;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new PromotionalPricingUsedEvent(Id, LeadSheetId, userId, CurrentUses));

        // Deactivate if max uses reached
        if (MaxUses.HasValue && CurrentUses >= MaxUses.Value)
        {
            IsActive = false;
            _domainEvents.Add(new PromotionalPricingExpiredEvent(Id, LeadSheetId, "Max uses reached"));
        }
    }

    /// <summary>
    /// Deactivate the promotion
    /// </summary>
    public void Deactivate(string reason)
    {
        if (!IsActive) return;

        IsActive = false;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new PromotionalPricingDeactivatedEvent(Id, LeadSheetId, reason));
    }

    /// <summary>
    /// Extend the promotion end date
    /// </summary>
    public void ExtendPromotion(DateTime newEndDate, string reason)
    {
        if (newEndDate <= EndDate)
            throw new DomainException("New end date must be after current end date");

        var oldEndDate = EndDate;
        EndDate = newEndDate;
        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new PromotionalPricingExtendedEvent(Id, LeadSheetId, oldEndDate, newEndDate, reason));
    }

    /// <summary>
    /// Update promotional pricing details
    /// </summary>
    public void UpdatePromotion(
        decimal? newPromotionalPrice = null,
        decimal? newDiscountPercentage = null,
        string? newDescription = null)
    {
        if (newPromotionalPrice.HasValue)
        {
            if (newPromotionalPrice.Value < 0)
                throw new DomainException("Promotional price cannot be negative");
            PromotionalPrice = newPromotionalPrice.Value;
        }

        if (newDiscountPercentage.HasValue)
        {
            if (newDiscountPercentage.Value < 0 || newDiscountPercentage.Value > 100)
                throw new DomainException("Discount percentage must be between 0 and 100");
            DiscountPercentage = newDiscountPercentage.Value;
        }

        if (newDescription != null)
        {
            Description = newDescription;
        }

        UpdatedAt = DateTime.UtcNow;

        _domainEvents.Add(new PromotionalPricingUpdatedEvent(Id, LeadSheetId));
    }

    /// <summary>
    /// Get remaining uses for this promotion
    /// </summary>
    public int? GetRemainingUses()
    {
        if (!MaxUses.HasValue) return null;
        return Math.Max(0, MaxUses.Value - CurrentUses);
    }

    /// <summary>
    /// Get days remaining in promotion
    /// </summary>
    public int GetDaysRemaining()
    {
        var remaining = EndDate - DateTime.UtcNow;
        return Math.Max(0, (int)remaining.TotalDays);
    }

    private static void ValidateInputs(
        string campaignName,
        decimal promotionalPrice,
        decimal discountPercentage,
        DateTime startDate,
        DateTime endDate)
    {
        if (string.IsNullOrWhiteSpace(campaignName))
            throw new DomainException("Campaign name is required");
        if (promotionalPrice < 0)
            throw new DomainException("Promotional price cannot be negative");
        if (discountPercentage < 0 || discountPercentage > 100)
            throw new DomainException("Discount percentage must be between 0 and 100");
        if (startDate >= endDate)
            throw new DomainException("Start date must be before end date");
        if (endDate <= DateTime.UtcNow)
            throw new DomainException("End date must be in the future");
    }
}