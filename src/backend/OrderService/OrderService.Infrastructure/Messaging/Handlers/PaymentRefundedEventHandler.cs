using Microsoft.Extensions.Logging;
using OrderService.Domain.Enums;
using OrderService.Domain.Repositories;
using Shared.Messaging.Events;

namespace OrderService.Infrastructure.Messaging.Handlers;

/// <summary>
/// Handler for PaymentRefunded integration events from Payment Service.
/// Transitions order from Paid/Completed to Refunded status.
/// Implements idempotency - duplicate events are safely ignored.
/// </summary>
public sealed class PaymentRefundedEventHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<PaymentRefundedEventHandler> _logger;

    public PaymentRefundedEventHandler(
        IOrderRepository orderRepository,
        ILogger<PaymentRefundedEventHandler> logger)
    {
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public async Task HandleAsync(PaymentRefundedEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing PaymentRefunded event for Order {OrderId}, Payment {PaymentId}, Reason: {Reason}",
            @event.OrderId, @event.PaymentId, @event.RefundReason);

        try
        {
            // Load order from event store
            var order = await _orderRepository.LoadAsync(@event.OrderId);

            // Validate state transition (idempotent check)
            if (order.Status != OrderStatus.Paid && order.Status != OrderStatus.Completed)
            {
                if (order.Status == OrderStatus.Refunded)
                {
                    _logger.LogWarning(
                        "Order {OrderId} is already refunded. Event ignored (idempotent).",
                        @event.OrderId);
                    return;
                }

                _logger.LogWarning(
                    "Order {OrderId} is in {Status} status, cannot mark as refunded. Event ignored.",
                    @event.OrderId, order.Status);
                return;
            }

            // Apply domain state transition
            order.MarkAsRefunded(@event.PaymentId, @event.RefundReason);

            // Persist new event to event store
            await _orderRepository.SaveAsync(order);

            _logger.LogInformation(
                "Order {OrderId} marked as refunded: {Reason}",
                @event.OrderId, @event.RefundReason ?? "No reason provided");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing PaymentRefunded event for Order {OrderId}",
                @event.OrderId);
            throw;
        }
    }
}
