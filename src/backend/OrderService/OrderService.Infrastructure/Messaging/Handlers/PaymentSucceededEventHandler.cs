using Microsoft.Extensions.Logging;
using OrderService.Application.IntegrationEvents;
using OrderService.Application.Repositories;
using OrderService.Application.Services;
using OrderService.Domain.Enums;
using OrderService.Domain.Repositories;
using Shared.Messaging.Events;

namespace OrderService.Infrastructure.Messaging.Handlers;

/// <summary>
/// Handler for PaymentSucceeded integration events from Payment Service.
/// Transitions order from PendingPayment to Paid status.
/// Emits OrderPaidIntegrationEvent for downstream services (FileDeliveryService).
/// Implements idempotency - duplicate events are safely ignored.
/// </summary>
public sealed class PaymentSucceededEventHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderReadModelRepository _readModelRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<PaymentSucceededEventHandler> _logger;

    public PaymentSucceededEventHandler(
        IOrderRepository orderRepository,
        IOrderReadModelRepository readModelRepository,
        IEventPublisher eventPublisher,
        ILogger<PaymentSucceededEventHandler> logger)
    {
        _orderRepository = orderRepository;
        _readModelRepository = readModelRepository;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task HandleAsync(PaymentSucceededEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing PaymentSucceeded event for Order {OrderId}, Payment {PaymentId}",
            @event.OrderId, @event.PaymentId);

        try
        {
            // Load order from event store
            var order = await _orderRepository.LoadAsync(@event.OrderId);

            // Validate state transition (idempotent check)
            if (order.Status != OrderStatus.PendingPayment)
            {
                _logger.LogWarning(
                    "Order {OrderId} is in {Status} status, cannot mark as paid. Event ignored (idempotent).",
                    @event.OrderId, order.Status);
                return;
            }

            // Apply domain state transition
            order.MarkAsPaid(@event.PaymentId);

            // Persist new event to event store
            await _orderRepository.SaveAsync(order);

            // Update read model
            var readModel = await _readModelRepository.GetByIdAsync(@event.OrderId);
            if (readModel != null)
            {
                readModel.Status = order.Status.ToString();
                readModel.CompletedAt = @event.ProcessedAt;
                await _readModelRepository.SaveAsync(readModel);
                
                _logger.LogInformation(
                    "Updated read model for Order {OrderId} to status {Status}",
                    @event.OrderId, readModel.Status);
            }
            else
            {
                _logger.LogWarning(
                    "Read model not found for Order {OrderId}, cannot update status",
                    @event.OrderId);
            }

            // Emit OrderPaidIntegrationEvent for downstream services (FileDeliveryService)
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

            await _eventPublisher.PublishAsync(orderPaidEvent);

            _logger.LogInformation(
                "OrderPaidIntegrationEvent published for Order {OrderId} to FileDeliveryService",
                @event.OrderId);

            _logger.LogInformation(
                "Order {OrderId} successfully marked as paid with Payment {PaymentId}",
                @event.OrderId, @event.PaymentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing PaymentSucceeded event for Order {OrderId}",
                @event.OrderId);
            throw;
        }
    }
}
