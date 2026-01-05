using DomainPaymentSucceededEvent = PaymentService.Domain.Events.PaymentSucceededEvent;
using DomainPaymentFailedEvent = PaymentService.Domain.Events.PaymentFailedEvent;

namespace PaymentService.Infrastructure.Messaging.Publishers;

/// <summary>
/// Interface for publishing domain events as integration events via MassTransit.
/// </summary>
public interface IDomainEventPublisher
{
    Task PublishPaymentSucceededAsync(DomainPaymentSucceededEvent domainEvent, CancellationToken cancellationToken = default);
    Task PublishPaymentFailedAsync(DomainPaymentFailedEvent domainEvent, CancellationToken cancellationToken = default);
}
