namespace OrderService.Domain.Events;

/// <summary>
/// Domain event representing an order creation.
/// Contains all information needed to reconstruct order state and send delivery email.
/// </summary>
public sealed record OrderCreatedEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    // Order Identity
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; } // Now non-nullable - guest users created for anonymous purchases
    public required Guid LeadSheetId { get; init; }

    // Pricing
    public required decimal Price { get; init; }
    public required string Currency { get; init; }

    // Email Delivery Details (denormalized for audit trail)
    public required string UserEmail { get; init; }
    public required string UserFullName { get; init; }
    public required bool IsAnonymousUser { get; init; }

    // LeadSheet Details (denormalized for audit trail)
    public required string LeadSheetTitle { get; init; }
    public required string? LeadSheetComposer { get; init; }
}
