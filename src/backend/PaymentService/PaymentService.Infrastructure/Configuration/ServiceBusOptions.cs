using System.ComponentModel.DataAnnotations;

namespace PaymentService.Infrastructure.Configuration;

/// <summary>
/// Azure Service Bus configuration options for PaymentService.
/// When configured, the service will publish events to Service Bus instead of RabbitMQ.
/// </summary>
public class ServiceBusOptions
{
    public const string SectionName = "ServiceBus";

    /// <summary>
    /// Azure Service Bus connection string.
    /// Format: Endpoint=sb://namespace.servicebus.windows.net/;SharedAccessKeyName=...
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Queue name for PaymentSucceeded events.
    /// </summary>
    public string PaymentSucceededQueueName { get; set; } = "payment-succeeded";

    /// <summary>
    /// Queue name for PaymentFailed events.
    /// </summary>
    public string PaymentFailedQueueName { get; set; } = "payment-failed";

    /// <summary>
    /// Queue name for PaymentRefunded events.
    /// </summary>
    public string PaymentRefundedQueueName { get; set; } = "payment-refunded";

    /// <summary>
    /// Indicates whether Service Bus is properly configured with a connection string.
    /// </summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
}
