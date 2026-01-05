using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Infrastructure.Messaging.Handlers;
using Shared.Messaging.Events;

namespace OrderService.Infrastructure.Messaging.Consumers;

/// <summary>
/// MassTransit consumer for PaymentRefunded events.
/// Handles payment refunds from PaymentService.
/// </summary>
public sealed class PaymentRefundedEventConsumer : IConsumer<PaymentRefundedEvent>
{
    private readonly PaymentRefundedEventHandler _handler;
    private readonly ILogger<PaymentRefundedEventConsumer> _logger;

    public PaymentRefundedEventConsumer(
        PaymentRefundedEventHandler handler,
        ILogger<PaymentRefundedEventConsumer> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentRefundedEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received PaymentRefundedEvent for Order {OrderId}, Payment {PaymentId}",
            message.OrderId, message.PaymentId);

        await _handler.HandleAsync(message, context.CancellationToken);

        _logger.LogInformation(
            "Successfully processed PaymentRefundedEvent for Order {OrderId}",
            message.OrderId);
    }
}
