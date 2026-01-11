using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Application.Interfaces;
using PaymentService.Domain.Enums;
using PaymentService.Infrastructure.Configuration;
using Stripe;

namespace PaymentService.Infrastructure.Providers.Stripe;

/// <summary>
/// Stripe payment provider implementation.
/// Implements IPaymentProvider to abstract Stripe SDK from domain logic.
/// </summary>
public sealed class StripePaymentProvider : IPaymentProvider
{
    private readonly ILogger<StripePaymentProvider> _logger;
    private readonly PaymentIntentService _paymentIntentService;
    private readonly RefundService _refundService;
    private readonly string _webhookSecret;

    public PaymentProvider ProviderType => PaymentProvider.Stripe;

    public StripePaymentProvider(
        IOptions<StripeOptions> options,
        ILogger<StripePaymentProvider> logger)
    {
        _logger = logger;
        var stripeOptions = options.Value;

        // Set Stripe API key from configuration
        StripeConfiguration.ApiKey = stripeOptions.SecretKey;

        // Initialize Stripe services
        _paymentIntentService = new PaymentIntentService();
        _refundService = new RefundService();

        // Get webhook secret for signature verification (optional)
        _webhookSecret = stripeOptions.WebhookSecret;
        
        if (string.IsNullOrEmpty(_webhookSecret))
        {
            _logger.LogWarning("Stripe webhook secret not configured. Webhook signature verification will be disabled.");
        }

        _logger.LogInformation("Stripe payment provider initialized.");
    }

    public async Task<PaymentProviderResult> CreatePaymentAsync(
        Guid orderId,
        Guid userId,
        long amountInCents,
        string currency,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Creating Stripe PaymentIntent for order {OrderId}, amount {Amount} {Currency}",
                orderId, amountInCents / 100m, currency);

            var options = new PaymentIntentCreateOptions
            {
                Amount = amountInCents,
                Currency = currency.ToLowerInvariant(),
                AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                {
                    Enabled = true
                },
                Metadata = new Dictionary<string, string>
                {
                    { "order_id", orderId.ToString() },
                    { "user_id", userId.ToString() }
                }
            };

            // Add custom metadata
            if (metadata is not null)
            {
                foreach (var kvp in metadata)
                {
                    options.Metadata.TryAdd(kvp.Key, kvp.Value);
                }
            }

            var paymentIntent = await _paymentIntentService.CreateAsync(options, cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Stripe PaymentIntent created: {PaymentIntentId}, status: {Status}",
                paymentIntent.Id, paymentIntent.Status);

            return new PaymentProviderResult
            {
                ProviderPaymentId = paymentIntent.Id,
                ClientSecret = paymentIntent.ClientSecret,
                Status = paymentIntent.Status,
                Metadata = new Dictionary<string, string>
                {
                    { "payment_method_types", string.Join(",", paymentIntent.PaymentMethodTypes) }
                }
            };
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe API error creating payment intent: {Error}", ex.Message);
            throw new InvalidOperationException($"Payment provider error: {ex.Message}", ex);
        }
    }

    public Task<PaymentWebhookEvent?> VerifyAndParseWebhookAsync(
        string requestBody,
        string signatureHeader,
        string webhookSecret,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Verify webhook signature - CRITICAL for security
            // Note: throwOnApiVersionMismatch: false allows for version differences between Stripe CLI and Stripe.net
            var stripeEvent = EventUtility.ConstructEvent(
                requestBody,
                signatureHeader,
                webhookSecret,
                throwOnApiVersionMismatch: false);

            _logger.LogInformation(
                "Stripe webhook verified: event {EventId}, type {EventType}",
                stripeEvent.Id, stripeEvent.Type);

            // Parse based on event type
            if (stripeEvent.Type == "payment_intent.created")
            {
                var paymentIntent = (PaymentIntent)stripeEvent.Data.Object;

                return Task.FromResult<PaymentWebhookEvent?>(new PaymentWebhookEvent
                {
                    EventId = stripeEvent.Id,
                    EventType = stripeEvent.Type,
                    ProviderPaymentId = paymentIntent.Id,
                    Status = PaymentWebhookStatus.Processing, // Created state maps to Processing
                    AmountInCents = paymentIntent.Amount,
                    Currency = paymentIntent.Currency,
                    Metadata = paymentIntent.Metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                });
            }
            else if (stripeEvent.Type == "payment_intent.succeeded")
            {
                var paymentIntent = (PaymentIntent)stripeEvent.Data.Object;

                return Task.FromResult<PaymentWebhookEvent?>(new PaymentWebhookEvent
                {
                    EventId = stripeEvent.Id,
                    EventType = stripeEvent.Type,
                    ProviderPaymentId = paymentIntent.Id,
                    Status = PaymentWebhookStatus.Succeeded,
                    AmountInCents = paymentIntent.Amount,
                    Currency = paymentIntent.Currency,
                    Metadata = paymentIntent.Metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                });
            }
            else if (stripeEvent.Type == "payment_intent.payment_failed")
            {
                var paymentIntent = (PaymentIntent)stripeEvent.Data.Object;

                return Task.FromResult<PaymentWebhookEvent?>(new PaymentWebhookEvent
                {
                    EventId = stripeEvent.Id,
                    EventType = stripeEvent.Type,
                    ProviderPaymentId = paymentIntent.Id,
                    Status = PaymentWebhookStatus.Failed,
                    AmountInCents = paymentIntent.Amount,
                    Currency = paymentIntent.Currency,
                    ErrorMessage = paymentIntent.LastPaymentError?.Message,
                    ErrorCode = paymentIntent.LastPaymentError?.Code,
                    Metadata = paymentIntent.Metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                });
            }
            else if (stripeEvent.Type == "payment_intent.processing")
            {
                var paymentIntent = (PaymentIntent)stripeEvent.Data.Object;

                return Task.FromResult<PaymentWebhookEvent?>(new PaymentWebhookEvent
                {
                    EventId = stripeEvent.Id,
                    EventType = stripeEvent.Type,
                    ProviderPaymentId = paymentIntent.Id,
                    Status = PaymentWebhookStatus.Processing,
                    AmountInCents = paymentIntent.Amount,
                    Currency = paymentIntent.Currency,
                    Metadata = paymentIntent.Metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                });
            }
            else if (stripeEvent.Type == "payment_intent.canceled")
            {
                var paymentIntent = (PaymentIntent)stripeEvent.Data.Object;

                return Task.FromResult<PaymentWebhookEvent?>(new PaymentWebhookEvent
                {
                    EventId = stripeEvent.Id,
                    EventType = stripeEvent.Type,
                    ProviderPaymentId = paymentIntent.Id,
                    Status = PaymentWebhookStatus.Cancelled,
                    AmountInCents = paymentIntent.Amount,
                    Currency = paymentIntent.Currency,
                    Metadata = paymentIntent.Metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                });
            }
            else if (stripeEvent.Type == "charge.succeeded")
            {
                // charge.succeeded is sent alongside payment_intent.succeeded
                // We handle payment_intent events, so we can safely acknowledge and skip charge events
                _logger.LogInformation("Charge succeeded event received (will be handled via payment_intent.succeeded): {EventId}", stripeEvent.Id);
                var charge = (Charge)stripeEvent.Data.Object;
                
                return Task.FromResult<PaymentWebhookEvent?>(new PaymentWebhookEvent
                {
                    EventId = stripeEvent.Id,
                    EventType = stripeEvent.Type,
                    ProviderPaymentId = charge.PaymentIntentId ?? charge.Id,
                    Status = PaymentWebhookStatus.Succeeded,
                    AmountInCents = charge.Amount,
                    Currency = charge.Currency,
                    Metadata = charge.Metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                });
            }
            else if (stripeEvent.Type == "charge.updated")
            {
                // charge.updated events are informational, typically sent during payment processing
                // We acknowledge them but don't need to update payment status
                _logger.LogInformation("Charge updated event received (informational): {EventId}", stripeEvent.Id);
                var charge = (Charge)stripeEvent.Data.Object;
                
                return Task.FromResult<PaymentWebhookEvent?>(new PaymentWebhookEvent
                {
                    EventId = stripeEvent.Id,
                    EventType = stripeEvent.Type,
                    ProviderPaymentId = charge.PaymentIntentId ?? charge.Id,
                    Status = PaymentWebhookStatus.Processing,
                    AmountInCents = charge.Amount,
                    Currency = charge.Currency,
                    Metadata = charge.Metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                });
            }
            else if (stripeEvent.Type == "charge.refunded")
            {
                var charge = (Charge)stripeEvent.Data.Object;

                return Task.FromResult<PaymentWebhookEvent?>(new PaymentWebhookEvent
                {
                    EventId = stripeEvent.Id,
                    EventType = stripeEvent.Type,
                    ProviderPaymentId = charge.PaymentIntentId ?? charge.Id,
                    Status = PaymentWebhookStatus.Refunded,
                    AmountInCents = charge.AmountRefunded,
                    Currency = charge.Currency,
                    Metadata = new Dictionary<string, string>
                    {
                        { "refund_id", charge.Refunds.FirstOrDefault()?.Id ?? "unknown" },
                        { "reason", charge.Refunds.FirstOrDefault()?.Reason ?? "requested_by_customer" }
                    }
                });
            }

            // Unhandled event type
            _logger.LogWarning("Unhandled Stripe event type: {EventType}", stripeEvent.Type);
            return Task.FromResult<PaymentWebhookEvent?>(null);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe webhook verification failed: {Error}", ex.Message);
            return Task.FromResult<PaymentWebhookEvent?>(null);
        }
    }

    public async Task<PaymentRefundResult> RefundAsync(
        string providerPaymentId,
        long? amountInCents = null,
        string? reason = null,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Creating Stripe refund for PaymentIntent {PaymentIntentId}, amount {Amount}",
                providerPaymentId, amountInCents.HasValue ? $"{amountInCents.Value / 100m:F2}" : "full");

            var options = new RefundCreateOptions
            {
                PaymentIntent = providerPaymentId,
                Reason = reason switch
                {
                    not null when reason.Contains("duplicate", StringComparison.OrdinalIgnoreCase) => "duplicate",
                    not null when reason.Contains("fraudulent", StringComparison.OrdinalIgnoreCase) => "fraudulent",
                    _ => "requested_by_customer"
                }
            };

            // Set amount for partial refund (null = full refund)
            if (amountInCents.HasValue)
            {
                options.Amount = amountInCents.Value;
            }

            // Set idempotency key if provided
            var requestOptions = idempotencyKey is not null
                ? new RequestOptions { IdempotencyKey = idempotencyKey }
                : null;

            var refund = await _refundService.CreateAsync(options, requestOptions, cancellationToken);

            _logger.LogInformation(
                "Stripe refund created: {RefundId}, status: {Status}, amount: {Amount}",
                refund.Id, refund.Status, refund.Amount / 100m);

            return new PaymentRefundResult
            {
                ProviderRefundId = refund.Id,
                Status = refund.Status,
                AmountInCents = refund.Amount,
                Currency = refund.Currency,
                Metadata = refund.Metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
            };
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe API error creating refund: {Error}", ex.Message);
            throw new InvalidOperationException($"Payment provider error: {ex.Message}", ex);
        }
    }
}
