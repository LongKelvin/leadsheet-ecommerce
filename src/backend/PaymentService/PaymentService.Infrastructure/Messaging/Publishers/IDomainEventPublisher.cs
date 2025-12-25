using PaymentService.Domain.Events;

namespace PaymentService.Infrastructure.Messaging.Publishers;

/// <summary>
/// Interface for publishing domain events as integration events to RabbitMQ.
/// </summary>
public interface IDomainEventPublisher
{
    Task PublishPaymentSucceededAsync(PaymentSucceededEvent domainEvent, CancellationToken cancellationToken = default);
    Task PublishPaymentFailedAsync(PaymentFailedEvent domainEvent, CancellationToken cancellationToken = default);
    Task PublishPaymentRefundedAsync(PaymentRefundedEvent domainEvent, CancellationToken cancellationToken = default);
}
