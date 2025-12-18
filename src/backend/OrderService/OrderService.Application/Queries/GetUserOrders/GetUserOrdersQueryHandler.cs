using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs;
using OrderService.Application.Repositories;
using OrderService.Domain.Repositories;

namespace OrderService.Application.Queries.GetUserOrders;

/// <summary>
/// Handler for GetUserOrdersQuery. Retrieves paginated orders from read model.
/// </summary>
public sealed class GetUserOrdersQueryHandler : IRequestHandler<GetUserOrdersQuery, PagedResultDto<OrderDto>>
{
    private readonly IOrderReadModelRepository _readModelRepository;
    private readonly ILogger<GetUserOrdersQueryHandler> _logger;

    public GetUserOrdersQueryHandler(
        IOrderReadModelRepository readModelRepository,
        ILogger<GetUserOrdersQueryHandler> logger)
    {
        _readModelRepository = readModelRepository;
        _logger = logger;
    }

    public async Task<PagedResultDto<OrderDto>> Handle(GetUserOrdersQuery request, CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Retrieving orders for user {UserId}, page {Page}, pageSize {PageSize}",
            request.UserId, request.Page, request.PageSize);

        var (readModels, totalCount) = await _readModelRepository.GetByUserIdAsync(
            request.UserId,
            request.Page,
            request.PageSize,
            cancellationToken);

        var orderDtos = readModels.Select(rm => new OrderDto
        {
            Id = rm.Id,
            UserId = rm.UserId,
            LeadSheetId = rm.LeadSheetId,
            Price = rm.Price,
            Currency = rm.Currency,
            Status = rm.Status,
            CreatedAt = rm.CreatedAt,
            CompletedAt = rm.CompletedAt,
            FailureReason = rm.FailureReason,
            UserEmail = rm.UserEmail,
            UserFullName = rm.UserFullName,
            IsAnonymousUser = rm.IsAnonymousUser,
            LeadSheetTitle = rm.LeadSheetTitle,
            LeadSheetComposer = rm.LeadSheetComposer,
            DeliveryFileId = rm.DeliveryFileId,
            DeliveryFileUrl = rm.DeliveryFileUrl,
            DeliveryFileExpiresAt = rm.DeliveryFileExpiresAt,
            EmailSent = rm.EmailSent,
            EmailSentAt = rm.EmailSentAt,
            EmailDeliveryAttempts = rm.EmailDeliveryAttempts
        }).ToList();

        return new PagedResultDto<OrderDto>
        {
            Items = orderDtos,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }
}
