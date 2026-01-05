using FileDeliveryService.Application.Services;
using FileDeliveryService.Domain.Entities;
using FileDeliveryService.Domain.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Shared.Messaging.Events;

namespace FileDeliveryService.Application.Handlers;

/// <summary>
/// Handler for OrderPaid integration events.
/// Creates file delivery records and emits FileDeliveryPrepared event.
/// </summary>
public sealed class OrderPaidEventHandler
{
    private readonly IFileDeliveryRepository _deliveryRepository;
    private readonly ILeadServiceClient _leadServiceClient;
    private readonly IEventPublisher _eventPublisher;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OrderPaidEventHandler> _logger;

    public OrderPaidEventHandler(
        IFileDeliveryRepository deliveryRepository,
        ILeadServiceClient leadServiceClient,
        IEventPublisher eventPublisher,
        IConfiguration configuration,
        ILogger<OrderPaidEventHandler> logger)
    {
        _deliveryRepository = deliveryRepository;
        _leadServiceClient = leadServiceClient;
        _eventPublisher = eventPublisher;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task HandleAsync(OrderPaidEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing OrderPaid event for Order {OrderId}, User {UserId}",
            @event.OrderId, @event.UserId);

        // Idempotency check - don't create duplicate deliveries
        if (await _deliveryRepository.ExistsForOrderAsync(@event.OrderId, cancellationToken))
        {
            _logger.LogWarning(
                "File delivery already exists for Order {OrderId}. Event ignored (idempotent).",
                @event.OrderId);
            return;
        }

        var tokenValidityHours = GetTokenValidityHours();
        var tokenValidity = TimeSpan.FromHours(tokenValidityHours);
        var deliveryItems = new List<Shared.Messaging.Events.DeliveryItem>();

        foreach (var item in @event.LineItems)
        {
            // Get file storage info from LeadService
            var fileInfo = await _leadServiceClient.GetLeadSheetFileInfoAsync(item.LeadSheetId, cancellationToken);
            var storageObjectKey = fileInfo?.StorageObjectKey;

            if (string.IsNullOrEmpty(storageObjectKey))
            {
                _logger.LogWarning(
                    "Storage object key not found for LeadSheet {LeadSheetId} in Order {OrderId}",
                    item.LeadSheetId, @event.OrderId);
            }

            // Create delivery record
            var delivery = FileDelivery.Create(
                orderId: @event.OrderId,
                leadSheetId: item.LeadSheetId,
                userId: @event.UserId,
                buyerEmail: @event.BuyerEmail,
                leadSheetTitle: item.Title,
                storageObjectKey: storageObjectKey,
                tokenValidity: tokenValidity);

            await _deliveryRepository.AddAsync(delivery, cancellationToken);

            _logger.LogInformation(
                "Created file delivery {DeliveryId} for LeadSheet {LeadSheetId} in Order {OrderId}",
                delivery.Id, item.LeadSheetId, @event.OrderId);

            deliveryItems.Add(new Shared.Messaging.Events.DeliveryItem
            {
                LeadSheetId = item.LeadSheetId,
                Title = item.Title,
                Token = delivery.Token,
                ExpiresAt = delivery.ExpiresAt
            });
        }

        await _deliveryRepository.SaveChangesAsync(cancellationToken);

        // Emit FileDeliveryPrepared event for NotificationService
        var preparedEvent = new FileDeliveryPreparedEvent
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTime.UtcNow,
            OrderId = @event.OrderId,
            BuyerEmail = @event.BuyerEmail,
            BuyerName = @event.BuyerName,
            DeliveryItems = deliveryItems
        };

        await _eventPublisher.PublishAsync(preparedEvent, cancellationToken);

        _logger.LogInformation(
            "FileDeliveryPrepared event published for Order {OrderId} with {ItemCount} items",
            @event.OrderId, deliveryItems.Count);
    }

    private int GetTokenValidityHours()
    {
        var hoursKey = _configuration["Delivery:TokenValidityHours"];
        if (!string.IsNullOrEmpty(hoursKey))
        {
            var hoursValue = _configuration[hoursKey] ?? hoursKey;
            if (int.TryParse(hoursValue, out var hours))
            {
                return hours;
            }
        }
        return 48; // Default 48 hours
    }
}
