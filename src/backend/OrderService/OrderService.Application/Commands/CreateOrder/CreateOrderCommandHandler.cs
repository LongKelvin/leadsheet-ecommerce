using MediatR;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using OrderService.Application.Commands.CompleteOrder;
using OrderService.Application.Commands.FailOrder;
using OrderService.Application.DTOs;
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
/// Integrates with Payment Service for paid orders.
/// </summary>
public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, CreateOrderResponse>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderReadModelRepository _readModelRepository;
    private readonly ILeadServiceClient _leadServiceClient;
    private readonly IUserServiceClient _userServiceClient;
    private readonly IPaymentServiceClient _paymentServiceClient;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        IOrderRepository orderRepository,
        IOrderReadModelRepository readModelRepository,
        ILeadServiceClient leadServiceClient,
        IUserServiceClient userServiceClient,
        IPaymentServiceClient paymentServiceClient,
        IEventPublisher eventPublisher,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _orderRepository = orderRepository;
        _readModelRepository = readModelRepository;
        _leadServiceClient = leadServiceClient;
        _userServiceClient = userServiceClient;
        _paymentServiceClient = paymentServiceClient;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<CreateOrderResponse> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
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

        // Determine effective user ID: create guest user if anonymous
        Guid effectiveUserId;
        string userEmail = request.UserEmail;
        string userFullName = request.UserFullName;

        if (request.IsAnonymousUser || !request.UserId.HasValue)
        {
            _logger.LogInformation("Creating guest user for anonymous order with email {Email}", request.UserEmail);
            
            // Create guest user via UserService
            var guestUser = await _userServiceClient.CreateGuestUserAsync(
                request.UserEmail,
                request.UserFullName,
                cancellationToken);
            
            effectiveUserId = guestUser.GuestUserId;
            userEmail = guestUser.Email;
            userFullName = guestUser.FullName;
            
            _logger.LogInformation(
                "Guest user created: {GuestUserId} for email {Email}",
                effectiveUserId, userEmail);
        }
        else
        {
            // Fetch user details for registered users
            effectiveUserId = request.UserId.Value;
            
            var userInfo = await _userServiceClient.GetUserInfoAsync(
                effectiveUserId, cancellationToken);

            if (userInfo != null)
            {
                userEmail = userInfo.Email;
                userFullName = userInfo.FullName;
            }
            else
            {
                _logger.LogWarning("User {UserId} not found, using provided email", effectiveUserId);
            }
        }

        // Generate new order ID
        var orderId = Guid.NewGuid();

        // Create order aggregate with denormalized data
        // effectiveUserId is always a valid Guid (either registered user or guest user)
        var order = Order.Create(
            orderId: orderId,
            userId: effectiveUserId, // Now always non-null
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

        // Handle payment flow: Free vs Paid orders
        if (request.Price == 0)
        {
            // FREE ORDER FLOW: Skip payment, mark as Paid immediately
            _logger.LogInformation("Order {OrderId} is free ($0) - marking as paid immediately", order.Id);
            
            order.MarkAsPaid(paymentId: null); // No payment ID for free orders
            await _orderRepository.SaveAsync(order, cancellationToken);
            
            // Update read model status
            readModel.Status = order.Status.ToString();
            await _readModelRepository.SaveAsync(readModel, cancellationToken);
            
            _logger.LogInformation("Free order {OrderId} marked as paid", order.Id);
            
            // Return response with no clientSecret for free orders
            return new CreateOrderResponse
            {
                OrderId = order.Id,
                ClientSecret = null
            };
        }
        else
        {
            // PAID ORDER FLOW: Create payment via Payment Service
            try
            {
                _logger.LogInformation(
                    "Order {OrderId} requires payment - creating payment for ${Amount}",
                    order.Id, request.Price);

                // Convert price to cents for Payment Service
                long amountInCents = (long)(request.Price * 100);

                var paymentResponse = await _paymentServiceClient.CreatePaymentAsync(
                    orderId: order.Id,
                    userId: effectiveUserId, // Always valid Guid (registered or guest user)
                    amountInCents: amountInCents,
                    currency: request.Currency,
                    cancellationToken: cancellationToken);

                // Store PaymentId in order (metadata only, no event)
                order.SetPaymentId(paymentResponse.PaymentId);
                await _orderRepository.SaveAsync(order, cancellationToken);

                _logger.LogInformation(
                    "Payment {PaymentId} created for Order {OrderId} with client secret",
                    paymentResponse.PaymentId, order.Id);

                // NOTE: Order remains in PendingPayment status
                // Payment Service will publish PaymentSucceeded/PaymentFailed event
                // Consumer will transition order to Paid/Failed status
                
                // Return response with clientSecret for frontend payment flow
                return new CreateOrderResponse
                {
                    OrderId = order.Id,
                    ClientSecret = paymentResponse.ClientSecret
                };
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex,
                    "Payment Service unavailable for Order {OrderId}",
                    order.Id);
                
                // Order already persisted in PendingPayment status
                // Don't save again to avoid concurrency conflict
                // Frontend will show payment error to user
                
                throw new InvalidOperationException(
                    $"Failed to create payment for Order {order.Id}: Payment Service unavailable", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error creating payment for Order {OrderId}",
                    order.Id);
                
                // Mark order as failed
                order.Fail($"Payment creation failed: {ex.Message}");
                await _orderRepository.SaveAsync(order, cancellationToken);
                
                // Update read model
                readModel.Status = order.Status.ToString();
                await _readModelRepository.SaveAsync(readModel, cancellationToken);
                
                throw new InvalidOperationException(
                    $"Failed to create payment for Order {order.Id}", ex);
            }
        }
    }
}