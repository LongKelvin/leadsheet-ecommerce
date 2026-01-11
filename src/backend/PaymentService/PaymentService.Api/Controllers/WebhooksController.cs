using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PaymentService.Application.Interfaces;
using PaymentService.Domain.Enums;
using PaymentService.Infrastructure.Configuration;
using static PaymentService.Application.Interfaces.IPaymentProvider;

namespace PaymentService.Api.Controllers;

[ApiController]
[Route("api/payments/webhooks")]
public class WebhooksController : ControllerBase
{
    private readonly IPaymentProviderFactory _providerFactory;
    private readonly IPaymentRepository _repository;
    private readonly IMediator _mediator;
    private readonly StripeOptions _stripeOptions;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(
        IPaymentProviderFactory providerFactory,
        IPaymentRepository repository,
        IMediator mediator,
        IOptions<StripeOptions> stripeOptions,
        ILogger<WebhooksController> logger)
    {
        _providerFactory = providerFactory;
        _repository = repository;
        _mediator = mediator;
        _stripeOptions = stripeOptions.Value;
        _logger = logger;
    }

    /// <summary>
    /// Handles Stripe webhook events.
    /// This endpoint does NOT require authentication but verifies the webhook signature.
    /// </summary>
    /// <param name="provider">The payment provider name (e.g., "stripe").</param>
    /// <returns>200 OK if webhook processed successfully.</returns>
    [HttpPost("{provider}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> HandleWebhook(string provider)
    {
        try
        {
            // Read the raw request body
            using var reader = new StreamReader(Request.Body);
            var json = await reader.ReadToEndAsync();

            // Get the Stripe signature header
            var signature = Request.Headers["Stripe-Signature"].FirstOrDefault();

            if (string.IsNullOrEmpty(json))
            {
                _logger.LogWarning("Webhook received with missing body from provider {Provider}", provider);
                return BadRequest(new { error = "Missing webhook body." });
            }

            if (string.IsNullOrEmpty(signature))
            {
                _logger.LogWarning("Webhook received with missing signature from provider {Provider}", provider);
                return BadRequest(new { error = "Missing webhook signature." });
            }

            _logger.LogInformation(
                "Webhook received from provider {Provider} with signature {Signature}",
                provider,
                signature?.Substring(0, Math.Min(20, signature.Length)));

            // Get the appropriate provider
            var paymentProvider = _providerFactory.GetProvider(provider);

            // Get webhook secret from validated StripeOptions (no double-indirection)
            var webhookSecret = _stripeOptions.WebhookSecret;
            
            if (string.IsNullOrEmpty(webhookSecret))
            {
                _logger.LogError("Webhook secret not configured for provider {Provider}. Check Stripe:WebhookSecret in user-secrets or environment variables.", provider);
                return StatusCode(500, new { error = "Webhook secret not configured." });
            }

            // Verify and parse the webhook event (signature is guaranteed non-null by earlier check)
            var webhookEvent = await paymentProvider.VerifyAndParseWebhookAsync(json, signature!, webhookSecret);

            if (webhookEvent == null)
            {
                _logger.LogWarning("Failed to verify or parse webhook from provider {Provider}", provider);
                return BadRequest(new { error = "Invalid webhook signature or payload." });
            }

            _logger.LogInformation(
                "Webhook verified: EventId={EventId}, ProviderPaymentId={ProviderPaymentId}, Status={Status}",
                webhookEvent.EventId,
                webhookEvent.ProviderPaymentId,
                webhookEvent.Status);

            // Get the payment by provider payment ID
            var payment = await _repository.GetByProviderPaymentIdAsync(webhookEvent.ProviderPaymentId);

            if (payment == null)
            {
                _logger.LogWarning(
                    "Payment with provider ID {ProviderPaymentId} not found for webhook event {EventId}",
                    webhookEvent.ProviderPaymentId,
                    webhookEvent.EventId);
                // Return 200 to acknowledge receipt even if payment not found
                // This prevents webhook retries for legitimate but unprocessable events
                return Ok(new { message = "Payment not found but webhook acknowledged." });
            }

            // Idempotency check: Check if this event was already processed
            if (payment.IsProcessedByEvent(webhookEvent.EventId))
            {
                _logger.LogInformation(
                    "Webhook event {EventId} already processed for payment {PaymentId}",
                    webhookEvent.EventId,
                    payment.Id);
                return Ok(new { message = "Event already processed." });
            }

            // Check if payment is in a terminal state (Succeeded, Failed, Refunded, Cancelled)
            // Don't allow backwards transitions except for Refunded
            var isTerminalState = payment.Status == PaymentStatus.Succeeded || 
                                  payment.Status == PaymentStatus.Failed || 
                                  payment.Status == PaymentStatus.Cancelled;

            if (isTerminalState && webhookEvent.Status != PaymentWebhookStatus.Refunded)
            {
                _logger.LogInformation(
                    "Payment {PaymentId} is already in terminal state {CurrentStatus}, ignoring {EventType} event {EventId}",
                    payment.Id,
                    payment.Status,
                    webhookEvent.EventType,
                    webhookEvent.EventId);
                return Ok(new { message = $"Payment already in terminal state {payment.Status}." });
            }

            // Update payment status based on webhook event
            switch (webhookEvent.Status)
            {
                case PaymentWebhookStatus.Processing:
                    // Only mark as processing if not already in a later state
                    if (payment.Status == PaymentStatus.Created)
                    {
                        payment.MarkAsProcessing();
                        _logger.LogInformation(
                            "Payment {PaymentId} marked as processing via webhook event {EventId}",
                            payment.Id,
                            webhookEvent.EventId);
                    }
                    else
                    {
                        _logger.LogInformation(
                            "Payment {PaymentId} is already {Status}, skipping processing state from event {EventId}",
                            payment.Id,
                            payment.Status,
                            webhookEvent.EventId);
                    }
                    break;

                case PaymentWebhookStatus.Succeeded:
                    payment.MarkAsSucceeded(webhookEvent.EventId);
                    _logger.LogInformation(
                        "Payment {PaymentId} succeeded via webhook event {EventId}",
                        payment.Id,
                        webhookEvent.EventId);
                    break;

                case PaymentWebhookStatus.Failed:
                    // FIX #2: Correct parameter order - reason first, then providerErrorCode, then providerEventId
                    payment.MarkAsFailed(
                        reason: webhookEvent.ErrorMessage ?? "Payment failed",
                        providerErrorCode: webhookEvent.ErrorCode,
                        providerEventId: webhookEvent.EventId);
                    _logger.LogWarning(
                        "Payment {PaymentId} failed via webhook event {EventId}: {Reason} (ErrorCode: {ErrorCode})",
                        payment.Id,
                        webhookEvent.EventId,
                        webhookEvent.ErrorMessage,
                        webhookEvent.ErrorCode);
                    break;

                case PaymentWebhookStatus.Cancelled:
                    payment.MarkAsCancelled("Payment cancelled by customer");
                    _logger.LogInformation(
                        "Payment {PaymentId} cancelled via webhook event {EventId}",
                        payment.Id,
                        webhookEvent.EventId);
                    break;

                case PaymentWebhookStatus.Refunded:
                    var refundId = webhookEvent.Metadata?.TryGetValue("refund_id", out var rid) == true ? rid : "unknown";
                    var refundReason = webhookEvent.Metadata?.TryGetValue("reason", out var reason) == true ? reason : null;
                    
                    payment.MarkAsRefunded(
                        providerRefundId: refundId,
                        refundReason: refundReason,
                        providerEventId: webhookEvent.EventId);
                    
                    _logger.LogInformation(
                        "Payment {PaymentId} refunded via webhook event {EventId}, refund ID: {RefundId}",
                        payment.Id,
                        webhookEvent.EventId,
                        refundId);
                    break;

                default:
                    _logger.LogWarning(
                        "Unknown payment status {Status} in webhook event {EventId}",
                        webhookEvent.Status,
                        webhookEvent.EventId);
                    break;
            }

            // Persist the updated payment
            await _repository.UpdateAsync(payment);
            
            // SaveChangesAsync dispatches domain events automatically
            // The DbContext will handle this atomically
            await _repository.SaveChangesAsync();
            
            _logger.LogInformation(
                "Webhook event {EventId} processed successfully for payment {PaymentId}",
                payment.Id,
                webhookEvent.EventId);

            _logger.LogInformation(
                "Webhook event {EventId} processed successfully for payment {PaymentId}",
                payment.Id,
                webhookEvent.EventId);

            return Ok(new { message = "Webhook processed successfully." });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(
                ex,
                "Invalid provider or webhook signature from {Provider}",
                provider);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing webhook from provider {Provider}",
                provider);
            // Return 500 to trigger webhook retry from provider
            return StatusCode(500, new { error = "An error occurred while processing the webhook." });
        }
    }

    /// <summary>
    /// Health check for webhook endpoint.
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        return Ok(new { status = "healthy", endpoint = "webhooks" });
    }
}
