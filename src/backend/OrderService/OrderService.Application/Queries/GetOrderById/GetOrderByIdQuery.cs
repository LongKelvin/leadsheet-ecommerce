using MediatR;
using OrderService.Application.DTOs;

namespace OrderService.Application.Queries.GetOrderById;

/// <summary>
/// Query to retrieve a single order by ID from read model.
/// </summary>
public sealed record GetOrderByIdQuery : IRequest<OrderDto?>
{
    public Guid OrderId { get; init; }
}
