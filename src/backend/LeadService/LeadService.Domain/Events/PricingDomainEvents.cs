using LeadService.Domain.Entities;

namespace LeadService.Domain.Events;

// PriceHistory Events
public record PriceHistoryCreatedEvent(
    Guid PriceHistoryId,
    Guid LeadSheetId,
    decimal OldPrice,
    decimal NewPrice,
    PriceChangeType ChangeType,
    string ChangeReason,
    Guid ChangedBy) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

// PromotionalPricing Events
public record PromotionalPricingCreatedEvent(
    Guid PromotionId,
    Guid LeadSheetId,
    string CampaignName,
    decimal PromotionalPrice,
    decimal DiscountPercentage,
    DateTime StartDate,
    DateTime EndDate,
    Guid CreatedBy) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record PromotionalPricingUsedEvent(
    Guid PromotionId,
    Guid LeadSheetId,
    Guid UserId,
    int CurrentUses) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record PromotionalPricingExpiredEvent(
    Guid PromotionId,
    Guid LeadSheetId,
    string Reason) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record PromotionalPricingDeactivatedEvent(
    Guid PromotionId,
    Guid LeadSheetId,
    string Reason) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record PromotionalPricingExtendedEvent(
    Guid PromotionId,
    Guid LeadSheetId,
    DateTime OldEndDate,
    DateTime NewEndDate,
    string Reason) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record PromotionalPricingUpdatedEvent(
    Guid PromotionId,
    Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

// BulkPricingTier Events
public record BulkPricingTierCreatedEvent(
    Guid TierId,
    Guid LeadSheetId,
    int MinQuantity,
    int? MaxQuantity,
    decimal DiscountPercentage,
    string TierName,
    Guid CreatedBy) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record BulkPricingTierUpdatedEvent(
    Guid TierId,
    Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record BulkPricingTierActivatedEvent(
    Guid TierId,
    Guid LeadSheetId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record BulkPricingTierDeactivatedEvent(
    Guid TierId,
    Guid LeadSheetId,
    string Reason) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}