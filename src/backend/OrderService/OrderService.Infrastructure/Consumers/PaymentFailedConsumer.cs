using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Aggregates;
using OrderService.Domain.Enums;
using OrderService.Domain.Repositories;

namespace OrderService.Infrastructure.Consumers;

/// <summary>
/// Consumer for PaymentFailed integration events from Payment Service.
/// Transitions order from PendingPayment to Failed status.
/// Implements idempotency - duplicate events are safely ignored.
/// </summary>
public sealed class PaymentFailedConsumer : IConsumer<PaymentFailedIntegrationEvent>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<PaymentFailedConsumer> _logger;

    public PaymentFailedConsumer(
        IOrderRepository orderRepository,
        ILogger<PaymentFailedConsumer> logger)
    {
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentFailedIntegrationEvent> context)
    {
        var @event = context.Message;

        _logger.LogInformation(
            "Received PaymentFailed event for Order {OrderId}, Payment {PaymentId}, Reason: {Reason}",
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

            // TODO: Notify admin or trigger retry workflow
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing PaymentFailed event for Order {OrderId}",
                @event.OrderId);
            throw; // Trigger MassTransit retry policy
        }
    }
}

/// <summary>
/// Integration event structure from Payment Service.
/// </summary>
public sealed record PaymentFailedIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public required Guid PaymentId { get; init; }
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required string Provider { get; init; }
    public required string Reason { get; init; }
    public string? ProviderErrorCode { get; init; }
}
