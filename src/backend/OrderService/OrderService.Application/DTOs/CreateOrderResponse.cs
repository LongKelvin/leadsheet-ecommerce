namespace OrderService.Application.DTOs;

/// <summary>
/// Response model returned after order creation.
/// Includes clientSecret for paid orders to enable frontend payment flow.
/// </summary>
public sealed record CreateOrderResponse
{
    /// <summary>
    /// The unique identifier of the created order.
    /// </summary>
    public required Guid OrderId { get; init; }

    /// <summary>
    /// Stripe client secret for completing payment on the frontend.
    /// NULL for free orders (Price = 0).
    /// Present for paid orders (Price > 0).
    /// </summary>
    public string? ClientSecret { get; init; }
}
