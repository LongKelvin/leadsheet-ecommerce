using MassTransit;
using Microsoft.Extensions.Logging;
using PaymentService.Domain.Events;
using PaymentService.Infrastructure.Messaging.Events;

namespace PaymentService.Infrastructure.Messaging.Publishers;

/// <summary>
/// Domain event handler that publishes integration events to RabbitMQ.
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

    public async Task PublishPaymentSucceededAsync(PaymentSucceededEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var integrationEvent = new PaymentSucceededIntegrationEvent
        {
            PaymentId = domainEvent.PaymentId,
            OrderId = domainEvent.OrderId,
            UserId = domainEvent.UserId,
            Provider = domainEvent.Provider.ToString(),
            AmountInCents = domainEvent.Amount.AmountInCents,
            Currency = domainEvent.Amount.Currency,
            PaidAt = domainEvent.PaidAt,
            ProviderPaymentId = domainEvent.ProviderPaymentId
        };

        _logger.LogInformation(
            "Publishing PaymentSucceededIntegrationEvent for payment {PaymentId}, order {OrderId}",
            domainEvent.PaymentId, domainEvent.OrderId);

        await _publishEndpoint.Publish(integrationEvent, cancellationToken);

        _logger.LogInformation("PaymentSucceededIntegrationEvent published successfully.");
    }

    public async Task PublishPaymentFailedAsync(PaymentFailedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var integrationEvent = new PaymentFailedIntegrationEvent
        {
            PaymentId = domainEvent.PaymentId,
            OrderId = domainEvent.OrderId,
            UserId = domainEvent.UserId,
            Provider = domainEvent.Provider.ToString(),
            Reason = domainEvent.Reason,
            ProviderErrorCode = domainEvent.ProviderErrorCode
        };

        _logger.LogInformation(
            "Publishing PaymentFailedIntegrationEvent for payment {PaymentId}, order {OrderId}",
            domainEvent.PaymentId, domainEvent.OrderId);

        await _publishEndpoint.Publish(integrationEvent, cancellationToken);

        _logger.LogInformation("PaymentFailedIntegrationEvent published successfully.");
    }

    public async Task PublishPaymentRefundedAsync(PaymentRefundedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var integrationEvent = new PaymentRefundedIntegrationEvent
        {
            PaymentId = domainEvent.PaymentId,
            OrderId = domainEvent.OrderId,
            UserId = domainEvent.UserId,
            Provider = domainEvent.Provider.ToString(),
            AmountInCents = domainEvent.Amount.AmountInCents,
            Currency = domainEvent.Amount.Currency,
            RefundedAt = domainEvent.RefundedAt,
            ProviderPaymentId = domainEvent.ProviderPaymentId,
            ProviderRefundId = domainEvent.ProviderRefundId,
            RefundReason = domainEvent.RefundReason
        };

        _logger.LogInformation(
            "Publishing PaymentRefundedIntegrationEvent for payment {PaymentId}, order {OrderId}",
            domainEvent.PaymentId, domainEvent.OrderId);

        await _publishEndpoint.Publish(integrationEvent, cancellationToken);

        _logger.LogInformation("PaymentRefundedIntegrationEvent published successfully.");
    }
}
