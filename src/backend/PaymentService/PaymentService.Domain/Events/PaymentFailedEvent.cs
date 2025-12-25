using PaymentService.Domain.Enums;

namespace PaymentService.Domain.Events;

/// <summary>
/// Domain event raised when a payment fails or is declined.
/// </summary>
public sealed record PaymentFailedEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;

    public required Guid PaymentId { get; init; }
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required PaymentProvider Provider { get; init; }
    public required string Reason { get; init; }
    public string? ProviderErrorCode { get; init; }
    public string? ProviderEventId { get; init; }
}
