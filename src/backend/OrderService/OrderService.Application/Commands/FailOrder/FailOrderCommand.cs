using MediatR;

namespace OrderService.Application.Commands.FailOrder;

/// <summary>
/// Command to mark an order as failed with a reason.
/// </summary>
public sealed record FailOrderCommand : IRequest<Unit>
{
    public Guid OrderId { get; init; }
    public string FailureReason { get; init; } = string.Empty;
}
