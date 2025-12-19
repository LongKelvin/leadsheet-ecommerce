using MediatR;
using PaymentService.Application.DTOs;

namespace PaymentService.Application.Queries.GetPayment;

/// <summary>
/// Query to get payment details by ID.
/// Follows CQRS pattern - read operation.
/// </summary>
public sealed record GetPaymentQuery : IRequest<PaymentResponse?>
{
    public required Guid PaymentId { get; init; }
}

/// <summary>
/// Query to get payment by order ID.
/// </summary>
public sealed record GetPaymentByOrderQuery : IRequest<PaymentResponse?>
{
    public required Guid OrderId { get; init; }
}
