using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.IntegrationEvents;
using OrderService.Application.Repositories;
using OrderService.Application.Services;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Repositories;

namespace OrderService.Application.Commands.CompleteOrder;

/// <summary>
/// Handler for CompleteOrderCommand. Marks order as completed with delivery file details,
/// updates read model, and publishes integration event for email delivery.
/// </summary>
public sealed class CompleteOrderCommandHandler : IRequestHandler<CompleteOrderCommand, Unit>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderReadModelRepository _readModelRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<CompleteOrderCommandHandler> _logger;

    public CompleteOrderCommandHandler(
        IOrderRepository orderRepository,
        IOrderReadModelRepository readModelRepository,
        IEventPublisher eventPublisher,
        ILogger<CompleteOrderCommandHandler> logger)
    {
        _orderRepository = orderRepository;
        _readModelRepository = readModelRepository;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<Unit> Handle(CompleteOrderCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Completing order {OrderId} with delivery file {DeliveryFileId}",
            request.OrderId, request.DeliveryFileId);

        // Load order from event store
        var order = await _orderRepository.LoadAsync(request.OrderId, cancellationToken);
        if (order == null)
        {
            throw new OrderNotFoundException(request.OrderId);
        }

        // Complete order aggregate
        order.Complete(
            request.DeliveryFileId,
            request.DeliveryFileUrl,
            request.DeliveryFileExpiresAt);

        // Save events
        await _orderRepository.SaveAsync(order, cancellationToken);

        // Update read model
        var readModel = await _readModelRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (readModel != null)
        {
            readModel.Status = order.Status.ToString();
            readModel.CompletedAt = DateTime.UtcNow;
            readModel.DeliveryFileId = request.DeliveryFileId;
            readModel.DeliveryFileUrl = request.DeliveryFileUrl;
            readModel.DeliveryFileExpiresAt = request.DeliveryFileExpiresAt;

            await _readModelRepository.SaveAsync(readModel, cancellationToken);
        }

        // Publish integration event for email delivery
        await _eventPublisher.PublishAsync(new OrderCompletedIntegrationEvent
        {
            OrderId = order.Id,
            UserId = order.UserId,
            LeadSheetId = order.LeadSheetId,
            UserEmail = order.UserEmail,
            UserFullName = order.UserFullName,
            LeadSheetTitle = order.LeadSheetTitle,
            LeadSheetComposer = order.LeadSheetComposer ?? string.Empty,
            DeliveryFileUrl = request.DeliveryFileUrl,
            DeliveryFileExpiresAt = request.DeliveryFileExpiresAt,
            CompletedAt = DateTime.UtcNow
        }, cancellationToken);

        _logger.LogInformation(
            "Order {OrderId} completed successfully, email delivery event published",
            request.OrderId);

        return Unit.Value;
    }
}
