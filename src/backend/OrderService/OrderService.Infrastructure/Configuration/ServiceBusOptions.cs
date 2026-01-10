namespace OrderService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for Azure Service Bus messaging.
/// When ConnectionString is configured, the service will use Azure Service Bus instead of RabbitMQ.
/// </summary>
public class ServiceBusOptions
{
    public const string SectionName = "ServiceBus";

    /// <summary>
    /// Azure Service Bus connection string. If empty, RabbitMQ will be used instead.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Queue name for payment succeeded events.
    /// </summary>
    public string PaymentSucceededQueueName { get; set; } = "orderservice-payment-succeeded";

    /// <summary>
    /// Queue name for payment failed events.
    /// </summary>
    public string PaymentFailedQueueName { get; set; } = "orderservice-payment-failed";

    /// <summary>
    /// Queue name for payment refunded events.
    /// </summary>
    public string PaymentRefundedQueueName { get; set; } = "orderservice-payment-refunded";

    /// <summary>
    /// Returns true if Azure Service Bus is configured (ConnectionString is not empty).
    /// </summary>
    public bool IsConfigured => !string.IsNullOrEmpty(ConnectionString);
}
