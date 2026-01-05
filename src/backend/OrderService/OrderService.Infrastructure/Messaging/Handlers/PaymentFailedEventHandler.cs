using Microsoft.Extensions.Logging;
using OrderService.Domain.Enums;
using OrderService.Domain.Repositories;
using Shared.Messaging.Events;

namespace OrderService.Infrastructure.Messaging.Handlers;

/// <summary>
/// Handler for PaymentFailed integration events from Payment Service.
/// Transitions order from PendingPayment to Failed status.
/// Implements idempotency - duplicate events are safely ignored.
/// </summary>
public sealed class PaymentFailedEventHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<PaymentFailedEventHandler> _logger;

    public PaymentFailedEventHandler(
        IOrderRepository orderRepository,
        ILogger<PaymentFailedEventHandler> logger)
    {
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public async Task HandleAsync(PaymentFailedEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing PaymentFailed event for Order {OrderId}, Payment {PaymentId}, Reason: {Reason}",
            @event.OrderId, @event.PaymentId, @event.Reason);

        try
        {
            // Load order from event store
            var order = await _orderRepository.LoadAsync(@event.OrderId);

            // Validate state transition (idempotent check)
            if (order.Status != OrderStatus.PendingPayment)
            {
                _logger.LogWarning(
                    "Order {OrderId} is in {Status} status, cannot mark as failed. Event ignored (idempotent).",
                    @event.OrderId, order.Status);
                return;
            }

            // Apply domain state transition
            order.Fail(@event.Reason);

            // Persist new event to event store
            await _orderRepository.SaveAsync(order);

            _logger.LogWarning(
                "Order {OrderId} marked as failed due to payment failure: {Reason}",
                @event.OrderId, @event.Reason);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing PaymentFailed event for Order {OrderId}",
                @event.OrderId);
            throw;
        }
    }
}
