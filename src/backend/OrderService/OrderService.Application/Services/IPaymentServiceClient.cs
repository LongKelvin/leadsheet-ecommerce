using OrderService.Application.DTOs;

namespace OrderService.Application.Services;

/// <summary>
/// Client interface for communicating with Payment Service.
/// Handles synchronous HTTP calls for payment creation.
/// </summary>
public interface IPaymentServiceClient
{
    /// <summary>
    /// Creates a payment for a paid order via Payment Service REST API.
    /// </summary>
    /// <param name="orderId">Order ID requiring payment.</param>
    /// <param name="userId">User making the payment.</param>
    /// <param name="amountInCents">Amount in smallest currency unit (cents).</param>
    /// <param name="currency">ISO 4217 currency code (e.g., "USD").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Payment creation response with client secret for frontend.</returns>
    /// <exception cref="HttpRequestException">Thrown when Payment Service is unavailable.</exception>
    /// <exception cref="InvalidOperationException">Thrown when payment creation fails.</exception>
    Task<PaymentCreationResponse> CreatePaymentAsync(
        Guid orderId,
        Guid userId,
        long amountInCents,
        string currency,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets payment details by order ID.
    /// Used for idempotency when payment already exists for order.
    /// </summary>
    /// <param name="orderId">Order ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Existing payment details or null if not found.</returns>
    Task<PaymentCreationResponse?> GetPaymentByOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken = default);
}
