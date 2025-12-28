using System.ComponentModel.DataAnnotations;

namespace OrderService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for RabbitMQ messaging.
/// Secrets are loaded from user-secrets in Development or environment variables in Production.
/// </summary>
public class RabbitMQOptions
{
    public const string SectionName = "RabbitMQ";

    /// <summary>
    /// RabbitMQ host name.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ:HostName is required")]
    public string HostName { get; init; } = default!;

    /// <summary>
    /// RabbitMQ port.
    /// </summary>
    [Range(1, 65535)]
    public int Port { get; init; } = 5672;

    /// <summary>
    /// RabbitMQ username.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ:UserName is required")]
    public string UserName { get; init; } = default!;

    /// <summary>
    /// RabbitMQ password.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ:Password is required")]
    public string Password { get; init; } = default!;

    /// <summary>
    /// RabbitMQ virtual host.
    /// </summary>
    public string VirtualHost { get; init; } = "/";

    /// <summary>
    /// Exchange name for publishing order events.
    /// </summary>
    public string Exchange { get; init; } = "order.events";

    /// <summary>
    /// Exchange name where PaymentService publishes succeeded events.
    /// MassTransit uses the format: "Namespace:EventType"
    /// </summary>
    public string PaymentSucceededExchange { get; init; } = "PaymentService.Infrastructure.Messaging.Events:PaymentSucceededIntegrationEvent";

    /// <summary>
    /// Exchange name where PaymentService publishes failed events.
    /// </summary>
    public string PaymentFailedExchange { get; init; } = "PaymentService.Infrastructure.Messaging.Events:PaymentFailedIntegrationEvent";

    /// <summary>
    /// Exchange name where PaymentService publishes refunded events.
    /// </summary>
    public string PaymentRefundedExchange { get; init; } = "PaymentService.Infrastructure.Messaging.Events:PaymentRefundedIntegrationEvent";

    /// <summary>
    /// Queue name for OrderService payment succeeded consumer.
    /// </summary>
    public string PaymentSucceededQueue { get; init; } = "orderservice.payment.succeeded";

    /// <summary>
    /// Queue name for OrderService payment failed consumer.
    /// </summary>
    public string PaymentFailedQueue { get; init; } = "orderservice.payment.failed";

    /// <summary>
    /// Queue name for OrderService payment refunded consumer.
    /// </summary>
    public string PaymentRefundedQueue { get; init; } = "orderservice.payment.refunded";
}
