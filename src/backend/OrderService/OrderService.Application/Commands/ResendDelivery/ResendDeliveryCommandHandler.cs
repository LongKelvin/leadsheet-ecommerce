using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.IntegrationEvents;
using OrderService.Application.Repositories;
using OrderService.Application.Services;
using OrderService.Domain.Enums;

namespace OrderService.Application.Commands.ResendDelivery;

/// <summary>
/// Handler for ResendDeliveryCommand.
/// Re-emits OrderPaidIntegrationEvent to trigger file delivery process again.
/// </summary>
public sealed class ResendDeliveryCommandHandler : IRequestHandler<ResendDeliveryCommand, ResendDeliveryResult>
{
    private readonly IOrderReadModelRepository _readModelRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<ResendDeliveryCommandHandler> _logger;

    public ResendDeliveryCommandHandler(
        IOrderReadModelRepository readModelRepository,
        IEventPublisher eventPublisher,
        ILogger<ResendDeliveryCommandHandler> logger)
    {
        _readModelRepository = readModelRepository;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<ResendDeliveryResult> Handle(ResendDeliveryCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Processing resend delivery request for Order {OrderId} by User {UserId}",
            request.OrderId, request.UserId);

        // Get order from read model
        var order = await _readModelRepository.GetByIdAsync(request.OrderId, cancellationToken);

        if (order == null)
        {
            _logger.LogWarning("Order {OrderId} not found", request.OrderId);
            return ResendDeliveryResult.Failed("Order not found", ResendDeliveryErrorType.NotFound);
        }

        // Verify ownership
        if (order.UserId != request.UserId)
        {
            _logger.LogWarning(
                "User {UserId} attempted to resend delivery for Order {OrderId} owned by {OwnerId}",
                request.UserId, request.OrderId, order.UserId);
            return ResendDeliveryResult.Failed("You do not own this order", ResendDeliveryErrorType.Unauthorized);
        }

        // Verify order is in Paid status (or Completed)
        if (!Enum.TryParse<OrderStatus>(order.Status, out var status) ||
            (status != OrderStatus.Paid && status != OrderStatus.Completed))
        {
            _logger.LogWarning(
                "Cannot resend delivery for Order {OrderId} - invalid status {Status}",
                request.OrderId, order.Status);
            return ResendDeliveryResult.Failed(
                $"Cannot resend delivery - order status is {order.Status}",
                ResendDeliveryErrorType.InvalidStatus);
        }

        // Emit OrderPaidIntegrationEvent (FileDeliveryService will regenerate tokens)
        var orderPaidEvent = new OrderPaidIntegrationEvent
        {
            OrderId = order.Id,
            UserId = order.UserId,
            BuyerEmail = order.UserEmail,
            BuyerName = order.UserFullName,
            Items = new List<OrderPaidItem>
            {
                new OrderPaidItem
                {
                    LeadSheetId = order.LeadSheetId,
                    Title = order.LeadSheetTitle,
                    Price = order.Price
                }
            }
        };

        await _eventPublisher.PublishAsync(orderPaidEvent, cancellationToken);

        _logger.LogInformation(
            "Resend delivery initiated for Order {OrderId}. OrderPaidIntegrationEvent published.",
            request.OrderId);

        return ResendDeliveryResult.Succeeded();
    }
}
