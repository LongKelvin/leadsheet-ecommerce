using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Infrastructure.Messaging.Handlers;
using Shared.Messaging.Events;

namespace OrderService.Infrastructure.Messaging.Consumers;

/// <summary>
/// MassTransit consumer for PaymentSucceededEvent.
/// Receives payment success notifications and updates order status.
/// </summary>
public sealed class PaymentSucceededEventConsumer : IConsumer<PaymentSucceededEvent>
{
    private readonly PaymentSucceededEventHandler _handler;
    private readonly ILogger<PaymentSucceededEventConsumer> _logger;

    public PaymentSucceededEventConsumer(
        PaymentSucceededEventHandler handler,
        ILogger<PaymentSucceededEventConsumer> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentSucceededEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received PaymentSucceededEvent for Order {OrderId}, Payment {PaymentId}",
            message.OrderId, message.PaymentId);

        await _handler.HandleAsync(message, context.CancellationToken);

        _logger.LogInformation(
            "Successfully processed PaymentSucceededEvent for Order {OrderId}",
            message.OrderId);
    }
}
