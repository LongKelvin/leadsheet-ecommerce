namespace Shared.Messaging.Commands;

/// <summary>
/// Command to process a payment for an order.
/// Sent by OrderService.
/// Consumed by PaymentService.
/// </summary>
public record ProcessPaymentCommand
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "USD";
    public string PaymentMethodId { get; init; } = string.Empty;
    public Dictionary<string, string> Metadata { get; init; } = new();
}
