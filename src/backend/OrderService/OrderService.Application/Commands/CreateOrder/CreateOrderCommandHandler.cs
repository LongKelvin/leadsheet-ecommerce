using MediatR;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using OrderService.Application.Commands.CompleteOrder;
using OrderService.Application.Commands.FailOrder;
using OrderService.Application.IntegrationEvents;
using OrderService.Application.Models;
using OrderService.Application.Repositories;
using OrderService.Application.Services;
using OrderService.Domain.Aggregates;
using OrderService.Domain.Repositories;

namespace OrderService.Application.Commands.CreateOrder;

/// <summary>
/// Handler for CreateOrderCommand. Creates order aggregate, fetches denormalized data
/// from LeadService/UserService, saves to event store and read model, publishes integration event.
/// </summary>
public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Guid>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderReadModelRepository _readModelRepository;
    private readonly ILeadServiceClient _leadServiceClient;
    private readonly IUserServiceClient _userServiceClient;
    private readonly IEventPublisher _eventPublisher;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        IOrderRepository orderRepository,
        IOrderReadModelRepository readModelRepository,
        ILeadServiceClient leadServiceClient,
        IUserServiceClient userServiceClient,
        IEventPublisher eventPublisher,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _orderRepository = orderRepository;
        _readModelRepository = readModelRepository;
        _leadServiceClient = leadServiceClient;
        _userServiceClient = userServiceClient;
        _eventPublisher = eventPublisher;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    public async Task<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Creating order for leadsheet {LeadSheetId}, user {UserId}, anonymous: {IsAnonymous}",
            request.LeadSheetId, request.UserId, request.IsAnonymousUser);

        // Fetch leadsheet details from LeadService
        var leadsheetInfo = await _leadServiceClient.GetLeadSheetInfoAsync(
            request.LeadSheetId, cancellationToken);

        if (leadsheetInfo == null)
        {
            _logger.LogWarning("LeadSheet {LeadSheetId} not found", request.LeadSheetId);
            throw new InvalidOperationException($"LeadSheet {request.LeadSheetId} not found");
        }

        // Fetch user details if not anonymous
        string userEmail = request.UserEmail;
        string userFullName = request.UserFullName;

        if (!request.IsAnonymousUser && request.UserId.HasValue)
        {
            var userInfo = await _userServiceClient.GetUserInfoAsync(
                request.UserId.Value, cancellationToken);

            if (userInfo != null)
            {
                userEmail = userInfo.Email;
                userFullName = userInfo.FullName;
            }
            else
            {
                _logger.LogWarning("User {UserId} not found, using provided email", request.UserId);
            }
        }

        // Generate new order ID
        var orderId = Guid.NewGuid();

        // Create order aggregate with denormalized data
        var order = Order.Create(
            orderId: orderId,
            userId: request.UserId,
            leadSheetId: request.LeadSheetId,
            price: request.Price,
            currency: request.Currency,
            userEmail: userEmail,
            userFullName: userFullName,
            isAnonymousUser: request.IsAnonymousUser,
            leadSheetTitle: leadsheetInfo.Title,
            leadSheetComposer: leadsheetInfo.Composer);

        // Save to event store
        await _orderRepository.SaveAsync(order, cancellationToken);

        // Create read model
        var readModel = new OrderReadModel
        {
            Id = order.Id,
            UserId = order.UserId,
            LeadSheetId = order.LeadSheetId,
            Price = order.Price,
            Currency = order.Currency,
            Status = order.Status.ToString(),
            CreatedAt = order.CreatedAt,
            UserEmail = order.UserEmail,
            UserFullName = order.UserFullName,
            IsAnonymousUser = order.IsAnonymousUser,
            LeadSheetTitle = order.LeadSheetTitle,
            LeadSheetComposer = order.LeadSheetComposer ?? string.Empty,
            EmailSent = false,
            EmailDeliveryAttempts = 0
        };

        await _readModelRepository.SaveAsync(readModel, cancellationToken);

        // Publish integration event for analytics/audit
        await _eventPublisher.PublishAsync(new OrderCreatedIntegrationEvent
        {
            OrderId = order.Id,
            UserId = order.UserId,
            LeadSheetId = order.LeadSheetId,
            Price = order.Price,
            Currency = order.Currency,
            IsAnonymousUser = order.IsAnonymousUser,
            CreatedAt = order.CreatedAt
        }, cancellationToken);

        _logger.LogInformation("Order {OrderId} created successfully", order.Id);

        // Capture values needed for background task
        var createdOrderId = order.Id;
        var orderPrice = order.Price;

        // MOCK PAYMENT PROCESSING - Background Task (for MVP testing only)
        _ = Task.Run(async () =>
        {
            try
            {
                _logger.LogInformation("[MOCK PAYMENT] Starting payment processing for order {OrderId}", createdOrderId);

                // Simulate payment processing delay (2 seconds)
                await Task.Delay(2000);

                _logger.LogInformation("[MOCK PAYMENT] Processing completed, updating order {OrderId}", createdOrderId);

                // Create a new DI scope for background task using IServiceScopeFactory
                using (var scope = _serviceScopeFactory.CreateScope())
                {
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                    // Simple mock logic: orders <= $50 succeed, > $50 fail
                    if (orderPrice <= 50)
                    {
                        _logger.LogInformation("[MOCK PAYMENT] Payment successful for order {OrderId}", createdOrderId);
                        await mediator.Send(new CompleteOrderCommand
                        {
                            OrderId = createdOrderId,
                            DeliveryFileId = Guid.Empty,
                            DeliveryFileUrl = string.Empty,
                            DeliveryFileExpiresAt = DateTime.UtcNow.AddDays(30)
                        });
                        _logger.LogInformation("[MOCK PAYMENT] Order {OrderId} marked as completed", createdOrderId);
                    }
                    else
                    {
                        _logger.LogWarning("[MOCK PAYMENT] Payment failed for order {OrderId} (price > $50)", createdOrderId);
                        await mediator.Send(new FailOrderCommand
                        {
                            OrderId = createdOrderId,
                            FailureReason = "Mock payment failed: Amount exceeds $50"
                        });
                        _logger.LogWarning("[MOCK PAYMENT] Order {OrderId} marked as failed", createdOrderId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[MOCK PAYMENT] Error processing payment for order {OrderId}", createdOrderId);
                try
                {
                    using (var scope = _serviceScopeFactory.CreateScope())
                    {
                        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                        await mediator.Send(new FailOrderCommand
                        {
                            OrderId = createdOrderId,
                            FailureReason = $"Payment processing error: {ex.Message}"
                        });
                    }
                }
                catch (Exception failEx)
                {
                    _logger.LogError(failEx, "Failed to mark order {OrderId} as failed", createdOrderId);
                }
            }
        });

        return createdOrderId;
    }
}