namespace NotificationService.Infrastructure.Messaging;

/// <summary>
/// RabbitMQ configuration options.
/// </summary>
public sealed class RabbitMQOptions
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    
    // Exchange for consuming FileDeliveryPrepared events
    public string FileDeliveryExchange { get; set; } = "filedelivery.events";
    public string FileDeliveryPreparedQueue { get; set; } = "notification.filedelivery.prepared";
}
