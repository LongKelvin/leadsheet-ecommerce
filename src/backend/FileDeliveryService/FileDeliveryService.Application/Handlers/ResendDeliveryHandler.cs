using FileDeliveryService.Application.IntegrationEvents;
using FileDeliveryService.Application.Services;
using FileDeliveryService.Domain.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FileDeliveryService.Application.Handlers;

/// <summary>
/// Handler for resending download links.
/// </summary>
public sealed class ResendDeliveryHandler
{
    private readonly IFileDeliveryRepository _deliveryRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ResendDeliveryHandler> _logger;

    public ResendDeliveryHandler(
        IFileDeliveryRepository deliveryRepository,
        IEventPublisher eventPublisher,
        IConfiguration configuration,
        ILogger<ResendDeliveryHandler> logger)
    {
        _deliveryRepository = deliveryRepository;
        _eventPublisher = eventPublisher;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Regenerates delivery tokens and re-emits FileDeliveryPrepared event.
    /// </summary>
    public async Task<ResendResult> ResendAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing resend request for Order {OrderId} by User {UserId}",
            orderId, userId);

        // Get existing deliveries for order
        var deliveries = await _deliveryRepository.GetByOrderIdAsync(orderId, cancellationToken);

        if (deliveries.Count == 0)
        {
            _logger.LogWarning(
                "Resend request failed: No deliveries found for Order {OrderId}",
                orderId);
            return ResendResult.NotFound("No deliveries found for this order");
        }

        // Validate ownership
        if (deliveries.Any(d => d.UserId != userId))
        {
            _logger.LogWarning(
                "Resend request failed: User {UserId} does not own Order {OrderId}",
                userId, orderId);
            return ResendResult.Unauthorized("You do not own this order");
        }

        var tokenValidityHours = GetTokenValidityHours();
        var tokenValidity = TimeSpan.FromHours(tokenValidityHours);
        var deliveryItems = new List<DeliveryItem>();
        string? buyerEmail = null;
        string? buyerName = null;

        foreach (var delivery in deliveries)
        {
            // Regenerate token
            delivery.RegenerateToken(tokenValidity);
            await _deliveryRepository.UpdateAsync(delivery, cancellationToken);

            buyerEmail ??= delivery.BuyerEmail;

            deliveryItems.Add(new DeliveryItem
            {
                LeadSheetId = delivery.LeadSheetId,
                Title = delivery.LeadSheetTitle,
                Token = delivery.Token,
                ExpiresAt = delivery.ExpiresAt
            });

            _logger.LogInformation(
                "Regenerated token for Delivery {DeliveryId}, new expiry: {ExpiresAt}",
                delivery.Id, delivery.ExpiresAt);
        }

        await _deliveryRepository.SaveChangesAsync(cancellationToken);

        // Emit FileDeliveryPrepared event
        var preparedEvent = new FileDeliveryPreparedIntegrationEvent
        {
            OrderId = orderId,
            BuyerEmail = buyerEmail!,
            BuyerName = buyerName,
            DeliveryItems = deliveryItems
        };

        await _eventPublisher.PublishAsync(preparedEvent, cancellationToken);

        _logger.LogInformation(
            "Resend completed for Order {OrderId}. FileDeliveryPrepared event published with {ItemCount} items",
            orderId, deliveryItems.Count);

        return ResendResult.Success();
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

/// <summary>
/// Result of a resend request.
/// </summary>
public sealed class ResendResult
{
    public bool IsSuccess { get; private set; }
    public string? Error { get; private set; }
    public ResendErrorType ErrorType { get; private set; }

    public static ResendResult Success() => new()
    {
        IsSuccess = true,
        ErrorType = ResendErrorType.None
    };

    public static ResendResult NotFound(string error) => new()
    {
        IsSuccess = false,
        Error = error,
        ErrorType = ResendErrorType.NotFound
    };

    public static ResendResult Unauthorized(string error) => new()
    {
        IsSuccess = false,
        Error = error,
        ErrorType = ResendErrorType.Unauthorized
    };

    public static ResendResult RateLimited(string error) => new()
    {
        IsSuccess = false,
        Error = error,
        ErrorType = ResendErrorType.RateLimited
    };
}

/// <summary>
/// Type of resend error.
/// </summary>
public enum ResendErrorType
{
    None,
    NotFound,
    Unauthorized,
    RateLimited
}
