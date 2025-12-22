using MediatR;
using Microsoft.Extensions.Logging;
using PaymentService.Application.DTOs;
using PaymentService.Application.Interfaces;
using PaymentService.Domain.Enums;

namespace PaymentService.Application.Commands.RefundPayment;

/// <summary>
/// Handler for RefundPaymentCommand.
/// Orchestrates payment refund with provider and domain update.
/// </summary>
public sealed class RefundPaymentCommandHandler : IRequestHandler<RefundPaymentCommand, RefundPaymentResponse>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentProviderFactory _providerFactory;
    private readonly ILogger<RefundPaymentCommandHandler> _logger;

    public RefundPaymentCommandHandler(
        IPaymentRepository paymentRepository,
        IPaymentProviderFactory providerFactory,
        ILogger<RefundPaymentCommandHandler> logger)
    {
        _paymentRepository = paymentRepository;
        _providerFactory = providerFactory;
        _logger = logger;
    }

    public async Task<RefundPaymentResponse> Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Processing refund request for payment {PaymentId} by user {UserId}",
            request.PaymentId, request.UserId);

        // 1. Get payment from repository
        var payment = await _paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken);
        if (payment is null)
        {
            _logger.LogWarning("Payment not found: {PaymentId}", request.PaymentId);
            throw new InvalidOperationException($"Payment {request.PaymentId} not found.");
        }

        // 2. Authorization: verify user owns this payment
        if (payment.UserId != request.UserId)
        {
            _logger.LogWarning(
                "User {UserId} attempted to refund payment {PaymentId} owned by user {OwnerId}",
                request.UserId, request.PaymentId, payment.UserId);
            throw new UnauthorizedAccessException($"User {request.UserId} is not authorized to refund this payment.");
        }

        // 3. Check if already refunded (idempotency) - check BEFORE status validation
        if (payment.Status == PaymentStatus.Refunded)
        {
            _logger.LogInformation("Payment {PaymentId} already refunded", request.PaymentId);
            return new RefundPaymentResponse
            {
                PaymentId = payment.Id,
                ProviderRefundId = payment.ProviderRefundId!,
                Status = payment.Status.ToString(),
                AmountInCents = payment.Amount.AmountInCents,
                Currency = payment.Amount.Currency,
                RefundedAt = payment.RefundedAt!.Value,
                Reason = payment.RefundReason
            };
        }

        // 4. Validate payment can be refunded (only succeeded payments)
        if (payment.Status != PaymentStatus.Succeeded)
        {
            _logger.LogWarning(
                "Cannot refund payment {PaymentId} with status {Status}",
                request.PaymentId, payment.Status);
            throw new InvalidOperationException($"Cannot refund payment with status {payment.Status}. Only succeeded payments can be refunded.");
        }

        // 5. Get payment provider
        var provider = _providerFactory.GetProvider(payment.Provider);

        // 6. Call provider refund API (Stripe)
        var refundResult = await provider.RefundAsync(
            payment.ProviderPaymentId,
            amountInCents: null, // Full refund
            reason: request.Reason,
            idempotencyKey: request.IdempotencyKey,
            cancellationToken);

        _logger.LogInformation(
            "Provider refund created: {ProviderRefundId}, status: {Status}",
            refundResult.ProviderRefundId, refundResult.Status);

        // 7. Update domain entity
        payment.MarkAsRefunded(
            providerRefundId: refundResult.ProviderRefundId,
            refundReason: request.Reason);

        // 8. Persist changes
        await _paymentRepository.UpdateAsync(payment, cancellationToken);
        await _paymentRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Payment {PaymentId} refunded successfully", payment.Id);

        // 9. Return response
        return new RefundPaymentResponse
        {
            PaymentId = payment.Id,
            ProviderRefundId = refundResult.ProviderRefundId,
            Status = payment.Status.ToString(),
            AmountInCents = payment.Amount.AmountInCents,
            Currency = payment.Amount.Currency,
            RefundedAt = payment.RefundedAt!.Value,
            Reason = request.Reason
        };
    }
}
