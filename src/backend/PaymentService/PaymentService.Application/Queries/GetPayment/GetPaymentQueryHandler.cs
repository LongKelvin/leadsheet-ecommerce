using MediatR;
using PaymentService.Application.DTOs;
using PaymentService.Application.Interfaces;

namespace PaymentService.Application.Queries.GetPayment;

/// <summary>
/// Handler for GetPaymentQuery.
/// </summary>
public sealed class GetPaymentQueryHandler : IRequestHandler<GetPaymentQuery, PaymentResponse?>
{
    private readonly IPaymentRepository _paymentRepository;

    public GetPaymentQueryHandler(IPaymentRepository paymentRepository)
    {
        _paymentRepository = paymentRepository;
    }

    public async Task<PaymentResponse?> Handle(GetPaymentQuery request, CancellationToken cancellationToken)
    {
        var payment = await _paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken);

        if (payment is null)
            return null;

        return new PaymentResponse
        {
            PaymentId = payment.Id,
            OrderId = payment.OrderId,
            UserId = payment.UserId,
            Provider = payment.Provider.ToString(),
            ProviderPaymentId = payment.ProviderPaymentId,
            AmountInCents = payment.Amount.AmountInCents,
            Currency = payment.Amount.Currency,
            Status = payment.Status.ToString(),
            CreatedAt = payment.CreatedAt,
            PaidAt = payment.PaidAt,
            FailureReason = payment.FailureReason
        };
    }
}

/// <summary>
/// Handler for GetPaymentByOrderQuery.
/// </summary>
public sealed class GetPaymentByOrderQueryHandler : IRequestHandler<GetPaymentByOrderQuery, PaymentResponse?>
{
    private readonly IPaymentRepository _paymentRepository;

    public GetPaymentByOrderQueryHandler(IPaymentRepository paymentRepository)
    {
        _paymentRepository = paymentRepository;
    }

    public async Task<PaymentResponse?> Handle(GetPaymentByOrderQuery request, CancellationToken cancellationToken)
    {
        var payment = await _paymentRepository.GetByOrderIdAsync(request.OrderId, cancellationToken);

        if (payment is null)
            return null;

        return new PaymentResponse
        {
            PaymentId = payment.Id,
            OrderId = payment.OrderId,
            UserId = payment.UserId,
            Provider = payment.Provider.ToString(),
            ProviderPaymentId = payment.ProviderPaymentId,
            AmountInCents = payment.Amount.AmountInCents,
            Currency = payment.Amount.Currency,
            Status = payment.Status.ToString(),
            CreatedAt = payment.CreatedAt,
            PaidAt = payment.PaidAt,
            FailureReason = payment.FailureReason
        };
    }
}
