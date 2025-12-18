using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs;
using OrderService.Application.Repositories;
using OrderService.Domain.Repositories;

namespace OrderService.Application.Queries.GetOrderById;

/// <summary>
/// Handler for GetOrderByIdQuery. Retrieves order from read model.
/// </summary>
public sealed class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDto?>
{
    private readonly IOrderReadModelRepository _readModelRepository;
    private readonly ILogger<GetOrderByIdQueryHandler> _logger;

    public GetOrderByIdQueryHandler(
        IOrderReadModelRepository readModelRepository,
        ILogger<GetOrderByIdQueryHandler> logger)
    {
        _readModelRepository = readModelRepository;
        _logger = logger;
    }

    public async Task<OrderDto?> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Retrieving order {OrderId}", request.OrderId);

        var readModel = await _readModelRepository.GetByIdAsync(request.OrderId, cancellationToken);

        if (readModel == null)
        {
            _logger.LogWarning("Order {OrderId} not found", request.OrderId);
            return null;
        }

        return new OrderDto
        {
            Id = readModel.Id,
            UserId = readModel.UserId,
            LeadSheetId = readModel.LeadSheetId,
            Price = readModel.Price,
            Currency = readModel.Currency,
            Status = readModel.Status,
            CreatedAt = readModel.CreatedAt,
            CompletedAt = readModel.CompletedAt,
            FailureReason = readModel.FailureReason,
            UserEmail = readModel.UserEmail,
            UserFullName = readModel.UserFullName,
            IsAnonymousUser = readModel.IsAnonymousUser,
            LeadSheetTitle = readModel.LeadSheetTitle,
            LeadSheetComposer = readModel.LeadSheetComposer,
            DeliveryFileId = readModel.DeliveryFileId,
            DeliveryFileUrl = readModel.DeliveryFileUrl,
            DeliveryFileExpiresAt = readModel.DeliveryFileExpiresAt,
            EmailSent = readModel.EmailSent,
            EmailSentAt = readModel.EmailSentAt,
            EmailDeliveryAttempts = readModel.EmailDeliveryAttempts
        };
    }
}
