using MediatR;
using PaymentService.Application.DTOs;

namespace PaymentService.Application.Commands.RefundPayment;

/// <summary>
/// Command to refund a successful payment.
/// Follows CQRS pattern - write operation.
/// </summary>
public sealed record RefundPaymentCommand : IRequest<RefundPaymentResponse>
{
    public required Guid PaymentId { get; init; }
    public required Guid UserId { get; init; }
    public string? Reason { get; init; }
    public string? IdempotencyKey { get; init; }
}
