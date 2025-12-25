using MediatR;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Enums;

namespace PaymentService.Application.Commands.CreatePayment;

/// <summary>
/// Command to create a new payment for an order.
/// Follows CQRS pattern - write operation.
/// </summary>
public sealed record CreatePaymentCommand : IRequest<CreatePaymentResponse>
{
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required PaymentProvider Provider { get; init; }
    public required long AmountInCents { get; init; }
    public required string Currency { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
}
