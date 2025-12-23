using MediatR;
using OrderService.Application.DTOs;

namespace OrderService.Application.Commands.CreateOrder;

/// <summary>
/// Command to create a new order with denormalized data for email delivery.
/// Integrates with LeadService for leadsheet details and UserService for user info.
/// </summary>
public sealed record CreateOrderCommand : IRequest<CreateOrderResponse>
{
    public Guid? UserId { get; init; }
    public Guid LeadSheetId { get; init; }
    public decimal Price { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string UserEmail { get; init; } = string.Empty;
    public string UserFullName { get; init; } = string.Empty;
    public bool IsAnonymousUser { get; init; }
}
