using MassTransit;
using Microsoft.Extensions.Logging;
using DomainPaymentSucceededEvent = PaymentService.Domain.Events.PaymentSucceededEvent;
using DomainPaymentFailedEvent = PaymentService.Domain.Events.PaymentFailedEvent;
using Shared.Messaging.Events;

namespace PaymentService.Infrastructure.Messaging.Publishers;

/// <summary>
/// Domain event handler that publishes integration events via MassTransit.
/// Converts domain events to integration events for cross-service communication.
/// </summary>
public sealed class DomainEventPublisher : IDomainEventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<DomainEventPublisher> _logger;

    public DomainEventPublisher(
        IPublishEndpoint publishEndpoint,
        ILogger<DomainEventPublisher> logger)
    {
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task PublishPaymentSucceededAsync(DomainPaymentSucceededEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var integrationEvent = new PaymentSucceededEvent
        {
            PaymentId = domainEvent.PaymentId,
            OrderId = domainEvent.OrderId,
            Amount = domainEvent.Amount.AmountInCents / 100m,
            Currency = domainEvent.Amount.Currency,
            PaymentMethod = domainEvent.Provider.ToString(),
            TransactionId = domainEvent.ProviderPaymentId,
            ProcessedAt = domainEvent.PaidAt
        };

        _logger.LogInformation(
            "Publishing PaymentSucceededEvent for payment {PaymentId}, order {OrderId}",
            domainEvent.PaymentId, domainEvent.OrderId);

        await _publishEndpoint.Publish(integrationEvent, cancellationToken);

        _logger.LogInformation("PaymentSucceededEvent published successfully.");
    }

    public async Task PublishPaymentFailedAsync(DomainPaymentFailedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var integrationEvent = new PaymentFailedEvent
        {
            PaymentId = domainEvent.PaymentId,
            OrderId = domainEvent.OrderId,
            Reason = domainEvent.Reason,
            ErrorCode = domainEvent.ProviderErrorCode,
            FailedAt = DateTime.UtcNow
        };

        _logger.LogInformation(
            "Publishing PaymentFailedEvent for payment {PaymentId}, order {OrderId}",
            domainEvent.PaymentId, domainEvent.OrderId);

        await _publishEndpoint.Publish(integrationEvent, cancellationToken);

        _logger.LogInformation("PaymentFailedEvent published successfully.");
    }
}
