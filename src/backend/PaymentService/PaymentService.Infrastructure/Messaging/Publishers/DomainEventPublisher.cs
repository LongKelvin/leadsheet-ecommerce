using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Domain.Events;
using PaymentService.Infrastructure.Configuration;
using PaymentService.Infrastructure.Messaging.Events;

namespace PaymentService.Infrastructure.Messaging.Publishers;

/// <summary>
/// Domain event handler that publishes integration events.
/// Uses Azure Service Bus when configured, otherwise falls back to RabbitMQ via MassTransit.
/// Converts domain events to integration events for cross-service communication.
/// </summary>
public sealed class DomainEventPublisher : IDomainEventPublisher
{
    private readonly IPublishEndpoint? _publishEndpoint;
    private readonly ServiceBusDomainEventPublisher _serviceBusPublisher;
    private readonly ServiceBusOptions _serviceBusOptions;
    private readonly ILogger<DomainEventPublisher> _logger;

    public DomainEventPublisher(
        ServiceBusDomainEventPublisher serviceBusPublisher,
        IOptions<ServiceBusOptions> serviceBusOptions,
        ILogger<DomainEventPublisher> logger,
        IPublishEndpoint? publishEndpoint = null)
    {
        _publishEndpoint = publishEndpoint;
        _serviceBusPublisher = serviceBusPublisher;
        _serviceBusOptions = serviceBusOptions.Value;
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

        if (_serviceBusOptions.IsConfigured)
        {
            await _serviceBusPublisher.PublishPaymentSucceededAsync(integrationEvent, cancellationToken);
        }
        else if (_publishEndpoint != null)
        {
            await _publishEndpoint.Publish(integrationEvent, cancellationToken);
        }
        else
        {
            _logger.LogWarning("No messaging system configured (neither Service Bus nor RabbitMQ)");
        }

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

        if (_serviceBusOptions.IsConfigured)
        {
            await _serviceBusPublisher.PublishPaymentFailedAsync(integrationEvent, cancellationToken);
        }
        else if (_publishEndpoint != null)
        {
            await _publishEndpoint.Publish(integrationEvent, cancellationToken);
        }
        else
        {
            _logger.LogWarning("No messaging system configured (neither Service Bus nor RabbitMQ)");
        }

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

        if (_serviceBusOptions.IsConfigured)
        {
            await _serviceBusPublisher.PublishPaymentRefundedAsync(integrationEvent, cancellationToken);
        }
        else if (_publishEndpoint != null)
        {
            await _publishEndpoint.Publish(integrationEvent, cancellationToken);
        }
        else
        {
            _logger.LogWarning("No messaging system configured (neither Service Bus nor RabbitMQ)");
        }

        _logger.LogInformation("PaymentRefundedIntegrationEvent published successfully.");
    }
}
