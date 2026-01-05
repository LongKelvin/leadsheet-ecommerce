using FileDeliveryService.Application.Handlers;
using MassTransit;
using Microsoft.Extensions.Logging;
using Shared.Messaging.Events;

namespace FileDeliveryService.Infrastructure.Messaging;

/// <summary>
/// MassTransit consumer for OrderPaid events.
/// Handles paid order notifications and initiates file delivery.
/// </summary>
public sealed class OrderPaidEventConsumer : IConsumer<OrderPaidEvent>
{
    private readonly OrderPaidEventHandler _handler;
    private readonly ILogger<OrderPaidEventConsumer> _logger;

    public OrderPaidEventConsumer(
        OrderPaidEventHandler handler,
        ILogger<OrderPaidEventConsumer> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderPaidEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received OrderPaidEvent for Order {OrderId}",
            message.OrderId);

        await _handler.HandleAsync(message, context.CancellationToken);

        _logger.LogInformation(
            "Successfully processed OrderPaidEvent for Order {OrderId}",
            message.OrderId);
    }
}
