using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Repositories;
using OrderService.Application.Services;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Repositories;

namespace OrderService.Application.Commands.FailOrder;

/// <summary>
/// Handler for FailOrderCommand. Marks order as failed and updates read model.
/// </summary>
public sealed class FailOrderCommandHandler : IRequestHandler<FailOrderCommand, Unit>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderReadModelRepository _readModelRepository;
    private readonly ILogger<FailOrderCommandHandler> _logger;

    public FailOrderCommandHandler(
        IOrderRepository orderRepository,
        IOrderReadModelRepository readModelRepository,
        ILogger<FailOrderCommandHandler> logger)
    {
        _orderRepository = orderRepository;
        _readModelRepository = readModelRepository;
        _logger = logger;
    }

    public async Task<Unit> Handle(FailOrderCommand request, CancellationToken cancellationToken)
    {
        _logger.LogWarning(
            "Failing order {OrderId} with reason: {Reason}",
            request.OrderId, request.FailureReason);

        // Load order from event store
        var order = await _orderRepository.LoadAsync(request.OrderId, cancellationToken);
        if (order == null)
        {
            throw new OrderNotFoundException(request.OrderId);
        }

        // Fail order aggregate
        order.Fail(request.FailureReason);

        // Save events
        await _orderRepository.SaveAsync(order, cancellationToken);

        // Update read model
        var readModel = await _readModelRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (readModel != null)
        {
            readModel.Status = order.Status.ToString();
            readModel.FailureReason = request.FailureReason;

            await _readModelRepository.SaveAsync(readModel, cancellationToken);
        }

        _logger.LogInformation("Order {OrderId} marked as failed", request.OrderId);

        return Unit.Value;
    }
}
