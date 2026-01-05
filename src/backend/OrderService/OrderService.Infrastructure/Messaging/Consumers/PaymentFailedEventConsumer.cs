using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Infrastructure.Messaging.Handlers;
using Shared.Messaging.Events;

namespace OrderService.Infrastructure.Messaging.Consumers;

/// <summary>
/// MassTransit consumer for PaymentFailedEvent.
/// Receives payment failure notifications and updates order status.
/// </summary>
public sealed class PaymentFailedEventConsumer : IConsumer<PaymentFailedEvent>
{
    private readonly PaymentFailedEventHandler _handler;
    private readonly ILogger<PaymentFailedEventConsumer> _logger;

    public PaymentFailedEventConsumer(
        PaymentFailedEventHandler handler,
        ILogger<PaymentFailedEventConsumer> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentFailedEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received PaymentFailedEvent for Order {OrderId}, Payment {PaymentId}",
            message.OrderId, message.PaymentId);

        await _handler.HandleAsync(message, context.CancellationToken);

        _logger.LogInformation(
            "Successfully processed PaymentFailedEvent for Order {OrderId}",
            message.OrderId);
    }
}
