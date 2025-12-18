namespace OrderService.Application.Services;

/// <summary>
/// Interface for payment processing service
/// </summary>
public interface IPaymentService
{
    /// <summary>
    /// Process payment for an order
    /// </summary>
    /// <param name="orderId">Order ID</param>
    /// <param name="amount">Payment amount</param>
    /// <param name="currency">Currency code</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if payment successful, false otherwise</returns>
    Task<PaymentResult> ProcessPaymentAsync(
        Guid orderId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Payment processing result
/// </summary>
public sealed class PaymentResult
{
    public bool Success { get; init; }
    public string? TransactionId { get; init; }
    public string? ErrorMessage { get; init; }
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;

    public static PaymentResult Successful(string transactionId) => new()
    {
        Success = true,
        TransactionId = transactionId,
        ProcessedAt = DateTime.UtcNow
    };

    public static PaymentResult Failed(string errorMessage) => new()
    {
        Success = false,
        ErrorMessage = errorMessage,
        ProcessedAt = DateTime.UtcNow
    };
}
