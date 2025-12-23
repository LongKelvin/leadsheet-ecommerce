using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Aggregates;
using OrderService.Domain.Enums;
using OrderService.Domain.Repositories;

namespace OrderService.Infrastructure.Consumers;

/// <summary>
/// Consumer for PaymentSucceeded integration events from Payment Service.
/// Transitions order from PendingPayment to Paid status.
/// Implements idempotency - duplicate events are safely ignored.
/// </summary>
public sealed class PaymentSucceededConsumer : IConsumer<PaymentSucceededIntegrationEvent>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<PaymentSucceededConsumer> _logger;

    public PaymentSucceededConsumer(
        IOrderRepository orderRepository,
        ILogger<PaymentSucceededConsumer> logger)
    {
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentSucceededIntegrationEvent> context)
    {
        var @event = context.Message;

        _logger.LogInformation(
            "Received PaymentSucceeded event for Order {OrderId}, Payment {PaymentId}",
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

            _logger.LogInformation(
                "Order {OrderId} successfully marked as paid with Payment {PaymentId}",
                @event.OrderId, @event.PaymentId);

            // TODO: Trigger delivery file creation workflow
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing PaymentSucceeded event for Order {OrderId}",
                @event.OrderId);
            throw; // Trigger MassTransit retry policy
        }
    }
}

/// <summary>
/// Integration event structure from Payment Service.
/// </summary>
public sealed record PaymentSucceededIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public required Guid PaymentId { get; init; }
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required string Provider { get; init; }
    public required long AmountInCents { get; init; }
    public required string Currency { get; init; }
    public required DateTime PaidAt { get; init; }
    public required string ProviderPaymentId { get; init; }
}
