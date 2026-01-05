using MassTransit;
using NotificationService.Application.Handlers;
using NotificationService.Application.IntegrationEvents;
using Shared.Messaging.Events;
using Microsoft.Extensions.Logging;

namespace NotificationService.Infrastructure.Messaging;

/// <summary>
/// MassTransit consumer for FileDeliveryPreparedEvent.
/// Receives messages from FileDeliveryService and triggers email notification.
/// </summary>
public sealed class FileDeliveryPreparedConsumer : IConsumer<FileDeliveryPreparedEvent>
{
    private readonly FileDeliveryPreparedEventHandler _handler;
    private readonly ILogger<FileDeliveryPreparedConsumer> _logger;

    public FileDeliveryPreparedConsumer(
        FileDeliveryPreparedEventHandler handler,
        ILogger<FileDeliveryPreparedConsumer> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<FileDeliveryPreparedEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Received FileDeliveryPreparedEvent for Order {OrderId}",
            message.OrderId);

        // Map to application integration event
        var integrationEvent = new FileDeliveryPreparedIntegrationEvent
        {
            EventId = message.EventId,
            OccurredAt = message.OccurredAt,
            OrderId = message.OrderId,
            BuyerEmail = message.BuyerEmail,
            BuyerName = message.BuyerName,
            DeliveryItems = message.DeliveryItems.Select(item => new NotificationService.Application.IntegrationEvents.DeliveryItem
            {
                LeadSheetId = item.LeadSheetId,
                Title = item.Title,
                Token = item.Token,
                ExpiresAt = item.ExpiresAt
            }).ToList()
        };

        await _handler.HandleAsync(integrationEvent, context.CancellationToken);

        _logger.LogInformation(
            "Successfully processed FileDeliveryPreparedEvent for Order {OrderId}",
            message.OrderId);
    }
}
