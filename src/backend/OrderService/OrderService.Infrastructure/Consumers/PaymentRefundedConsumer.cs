using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Aggregates;
using OrderService.Domain.Enums;
using OrderService.Domain.Repositories;

namespace OrderService.Infrastructure.Consumers;

/// <summary>
/// Consumer for PaymentRefunded integration events from Payment Service.
/// Transitions order from Paid/Completed to Refunded status.
/// Implements idempotency - duplicate events are safely ignored.
/// </summary>
public sealed class PaymentRefundedConsumer : IConsumer<PaymentRefundedIntegrationEvent>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<PaymentRefundedConsumer> _logger;

    public PaymentRefundedConsumer(
        IOrderRepository orderRepository,
        ILogger<PaymentRefundedConsumer> logger)
    {
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentRefundedIntegrationEvent> context)
    {
        var @event = context.Message;

        _logger.LogInformation(
            "Received PaymentRefunded event for Order {OrderId}, Payment {PaymentId}, Reason: {Reason}",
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

            // TODO: Invalidate delivery files if they exist
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing PaymentRefunded event for Order {OrderId}",
                @event.OrderId);
            throw; // Trigger MassTransit retry policy
        }
    }
}

/// <summary>
/// Integration event structure from Payment Service.
/// </summary>
public sealed record PaymentRefundedIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public required Guid PaymentId { get; init; }
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required string Provider { get; init; }
    public required long AmountInCents { get; init; }
    public required string Currency { get; init; }
    public required DateTime RefundedAt { get; init; }
    public required string ProviderRefundId { get; init; }
    public string? RefundReason { get; init; }
}
