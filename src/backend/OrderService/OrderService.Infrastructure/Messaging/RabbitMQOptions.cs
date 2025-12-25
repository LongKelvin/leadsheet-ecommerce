namespace OrderService.Infrastructure.Messaging;

/// <summary>
/// RabbitMQ connection and queue configuration options.
/// Follows the same pattern as LeadService and FileStorageService.
/// </summary>
public class RabbitMQOptions
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    
    /// <summary>
    /// Exchange name where PaymentService publishes events.
    /// MassTransit uses the format: "Namespace:EventType"
    /// </summary>
    public string PaymentSucceededExchange { get; set; } = "PaymentService.Infrastructure.Messaging.Events:PaymentSucceededIntegrationEvent";
    public string PaymentFailedExchange { get; set; } = "PaymentService.Infrastructure.Messaging.Events:PaymentFailedIntegrationEvent";
    public string PaymentRefundedExchange { get; set; } = "PaymentService.Infrastructure.Messaging.Events:PaymentRefundedIntegrationEvent";
    
    /// <summary>
    /// Queue names for OrderService consumers.
    /// </summary>
    public string PaymentSucceededQueue { get; set; } = "orderservice.payment.succeeded";
    public string PaymentFailedQueue { get; set; } = "orderservice.payment.failed";
    public string PaymentRefundedQueue { get; set; } = "orderservice.payment.refunded";
}
