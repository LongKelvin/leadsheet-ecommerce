using System.ComponentModel.DataAnnotations;

namespace FileDeliveryService.Infrastructure.Configuration;

/// <summary>
/// Azure Service Bus configuration options for FileDeliveryService.
/// When configured, the service uses Service Bus instead of RabbitMQ.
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
    /// Queue name for OrderPaid events (consumed).
    /// </summary>
    public string OrderPaidQueueName { get; set; } = "order-paid";

    /// <summary>
    /// Queue name for FileDeliveryPrepared events (published).
    /// </summary>
    public string FileDeliveryPreparedQueueName { get; set; } = "file-delivery-prepared";

    /// <summary>
    /// Indicates whether Service Bus is properly configured with a connection string.
    /// </summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
}
