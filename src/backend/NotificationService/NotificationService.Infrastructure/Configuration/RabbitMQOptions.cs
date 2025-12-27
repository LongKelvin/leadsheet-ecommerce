using System.ComponentModel.DataAnnotations;

namespace NotificationService.Infrastructure.Configuration;

/// <summary>
/// RabbitMQ messaging configuration options.
/// Binds to "RabbitMQ" section in configuration.
/// </summary>
public sealed class RabbitMQOptions
{
    public const string SectionName = "RabbitMQ";

    /// <summary>
    /// RabbitMQ server hostname.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ HostName is required")]
    public string HostName { get; set; } = string.Empty;

    /// <summary>
    /// RabbitMQ server port.
    /// </summary>
    [Range(1, 65535, ErrorMessage = "RabbitMQ Port must be between 1 and 65535")]
    public int Port { get; set; } = 5672;

    /// <summary>
    /// RabbitMQ username for authentication.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ UserName is required")]
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// RabbitMQ password for authentication.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ Password is required")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// RabbitMQ virtual host.
    /// </summary>
    public string VirtualHost { get; set; } = "/";

    /// <summary>
    /// Exchange for consuming FileDeliveryPrepared events.
    /// </summary>
    public string FileDeliveryExchange { get; set; } = "filedelivery.events";

    /// <summary>
    /// Queue for consuming FileDeliveryPrepared events.
    /// </summary>
    public string FileDeliveryPreparedQueue { get; set; } = "notification.filedelivery.prepared";
}
