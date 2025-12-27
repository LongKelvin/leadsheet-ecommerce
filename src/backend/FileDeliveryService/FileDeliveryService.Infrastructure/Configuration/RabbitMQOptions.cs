using System.ComponentModel.DataAnnotations;

namespace FileDeliveryService.Infrastructure.Configuration;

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
    /// Exchange for consuming OrderPaid events from OrderService.
    /// </summary>
    public string OrderPaidExchange { get; set; } = "order.events";

    /// <summary>
    /// Queue for consuming OrderPaid events.
    /// </summary>
    public string OrderPaidQueue { get; set; } = "filedelivery.order.paid";

    /// <summary>
    /// Exchange for publishing FileDeliveryPrepared events.
    /// </summary>
    public string FileDeliveryExchange { get; set; } = "filedelivery.events";
}
