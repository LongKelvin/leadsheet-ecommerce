using MediatR;

namespace OrderService.Application.Commands.CompleteOrder;

/// <summary>
/// Command to complete an order with delivery file details from FileStorageService.
/// </summary>
public sealed record CompleteOrderCommand : IRequest<Unit>
{
    public Guid OrderId { get; init; }
    public Guid DeliveryFileId { get; init; }
    public string DeliveryFileUrl { get; init; } = string.Empty;
    public DateTime DeliveryFileExpiresAt { get; init; }
}
