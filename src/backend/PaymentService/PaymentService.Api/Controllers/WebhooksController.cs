using MediatR;
using Microsoft.AspNetCore.Mvc;
using PaymentService.Application.Interfaces;
using PaymentService.Domain.Enums;
using static PaymentService.Application.Interfaces.IPaymentProvider;

namespace PaymentService.Api.Controllers;

[ApiController]
[Route("api/payments/webhooks")]
public class WebhooksController : ControllerBase
{
    private readonly IPaymentProviderFactory _providerFactory;
    private readonly IPaymentRepository _repository;
    private readonly IMediator _mediator;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(
        IPaymentProviderFactory providerFactory,
        IPaymentRepository repository,
        IMediator mediator,
        IConfiguration configuration,
        ILogger<WebhooksController> logger)
    {
        _providerFactory = providerFactory;
        _repository = repository;
        _mediator = mediator;
        _configuration = configuration;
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

            // Get webhook secret from configuration
            var webhookSecret = _configuration[$"{provider}:WebhookSecret"] ?? _configuration["Stripe:WebhookSecret"];
            
            if (string.IsNullOrEmpty(webhookSecret))
            {
                _logger.LogError("Webhook secret not configured for provider {Provider}", provider);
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

            // Begin explicit transaction to ensure atomicity between database commit and event publishing
            await using var transaction = await _repository.BeginTransactionAsync();
            try
            {
                // Update payment status based on webhook event
                switch (webhookEvent.Status)
                {
                    case PaymentWebhookStatus.Processing:
                        payment.MarkAsProcessing();
                        _logger.LogInformation(
                            "Payment {PaymentId} marked as processing via webhook event {EventId}",
                            payment.Id,
                            webhookEvent.EventId);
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
                
                // FIX #1 & #3: SaveChangesAsync now dispatches domain events automatically
                // Transaction ensures rollback if event publishing fails
                await _repository.SaveChangesAsync();
                
                // Commit transaction after successful event publishing
                await transaction.CommitAsync();
                
                _logger.LogInformation(
                    "Transaction committed successfully for payment {PaymentId} and webhook event {EventId}",
                    payment.Id,
                    webhookEvent.EventId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error processing webhook event {EventId} for payment {PaymentId}, rolling back transaction",
                    webhookEvent.EventId,
                    payment.Id);
                
                await transaction.RollbackAsync();
                throw; // Re-throw to trigger 500 response and webhook retry
            }

            _logger.LogInformation(
                "Webhook event {EventId} processed successfully for payment {PaymentId}",
                webhookEvent.EventId,
                payment.Id);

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
