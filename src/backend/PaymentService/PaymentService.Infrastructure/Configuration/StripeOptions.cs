using System.ComponentModel.DataAnnotations;

namespace PaymentService.Infrastructure.Configuration;

/// <summary>
/// Stripe payment provider configuration options.
/// Binds to "Stripe" section in configuration.
/// </summary>
public sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    /// <summary>
    /// Stripe API secret key for server-side API calls.
    /// </summary>
    [Required(ErrorMessage = "Stripe SecretKey is required")]
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Stripe publishable key for client-side integration.
    /// </summary>
    [Required(ErrorMessage = "Stripe PublishableKey is required")]
    public string PublishableKey { get; set; } = string.Empty;

    /// <summary>
    /// Stripe webhook secret for signature verification.
    /// Optional in development, required in production.
    /// </summary>
    public string WebhookSecret { get; set; } = string.Empty;
}
