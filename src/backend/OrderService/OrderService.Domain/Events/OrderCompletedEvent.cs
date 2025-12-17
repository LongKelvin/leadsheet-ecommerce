namespace OrderService.Domain.Events;

/// <summary>
/// Domain event representing order completion after successful payment.
/// Contains file delivery details for email notification.
/// </summary>
public sealed record OrderCompletedEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    public required Guid OrderId { get; init; }
    public required DateTime CompletedAt { get; init; }

    // File Delivery Details (for audit trail and email)
    public required Guid DeliveryFileId { get; init; }
    public required string DeliveryFileUrl { get; init; }
    public required DateTime DeliveryFileExpiresAt { get; init; }
}
