namespace PaymentService.Domain.Enums;

/// <summary>
/// Supported payment providers.
/// Additional providers can be added here without modifying core business logic.
/// </summary>
public enum PaymentProvider
{
    /// <summary>
    /// Stripe payment provider.
    /// </summary>
    Stripe = 0,

    /// <summary>
    /// PayPal payment provider (future implementation).
    /// </summary>
    PayPal = 1,

    /// <summary>
    /// Square payment provider (future implementation).
    /// </summary>
    Square = 2
}
