using MediatR;
using OrderService.Application.DTOs;

namespace OrderService.Application.Queries.GetUserOrders;

/// <summary>
/// Query to retrieve paginated list of orders for a specific user.
/// </summary>
public sealed record GetUserOrdersQuery : IRequest<PagedResultDto<OrderDto>>
{
    public Guid UserId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
